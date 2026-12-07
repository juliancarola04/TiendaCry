using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TiendaCry.Backend.Data;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Implementacion;

public class CuponRepositoryPsqlEF : ICuponRepository
{
    private static readonly string[] EstadosQueConsumenSaldo =
        ["PendienteEmision", "Activo", "Utilizado"];

    private readonly DataContext _dataContext;

    public CuponRepositoryPsqlEF(DataContext dataContext)
    {
        _dataContext = dataContext;
    }

    public async Task<Cupon> Reservar(int idSocio, string codigo, int monto)
    {
        if (monto <= 0 || string.IsNullOrWhiteSpace(codigo))
        {
            throw new ArgumentException("El cupón debe tener un código y un monto positivo.");
        }

        for (int intento = 1; ; intento++)
        {
            try
            {
                return await ReservarEnTransaccion(idSocio, codigo, monto);
            }
            catch (Exception e) when (intento < 3 && EsConflictoDeSerializacion(e))
            {
                continue;
            }
        }
    }

    private async Task<Cupon> ReservarEnTransaccion(int idSocio, string codigo, int monto)
    {
        await using var transaccion = await _dataContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        DateTime ahora = DateTime.UtcNow;

        Membresia? membresia = await _dataContext.Membresias
            .AsNoTracking()
            .Where(membresia => membresia.IdSocio == idSocio &&
                                membresia.FechaCancelacion == null &&
                                membresia.FechaInicio <= ahora &&
                                ahora < membresia.FechaFin)
            .OrderByDescending(membresia => membresia.FechaFin)
            .FirstOrDefaultAsync();

        if (membresia == null)
        {
            throw new EmisionCuponException("Necesitás una membresía vigente.");
        }

        long montoComprometido = await _dataContext.Cupones
            .Where(cupon => cupon.IdMembresia == membresia.Id &&
                            EstadosQueConsumenSaldo.Contains(cupon.EstadoCupon.Nombre))
            .SumAsync(cupon => (long)cupon.Monto);

        if (monto > membresia.MontoMensualCupones - montoComprometido)
        {
            throw new EmisionCuponException("No tenés saldo suficiente para este cupón.");
        }

        int idEstadoPendiente = await _dataContext.EstadosCupon
            .Where(estado => estado.Nombre == "PendienteEmision")
            .Select(estado => estado.Id)
            .SingleAsync();

        var cupon = new Cupon
        {
            Codigo = codigo,
            Monto = monto,
            FechaFin = membresia.FechaFin,
            IdMembresia = membresia.Id,
            IdEstadoCupon = idEstadoPendiente
        };

        _dataContext.Cupones.Add(cupon);

        try
        {
            await _dataContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return cupon;
        }
        catch
        {
            _dataContext.Entry(cupon).State = EntityState.Detached;
            throw;
        }
    }

    public async Task ConfirmarEmision(
        Cupon cupon, long idTiendaNube, DateTime fechaEmision)
    {
        int idEstadoActivo = await _dataContext.EstadosCupon
            .Where(estado => estado.Nombre == "Activo")
            .Select(estado => estado.Id)
            .SingleAsync();

        cupon.IdTiendaNube = idTiendaNube.ToString(CultureInfo.InvariantCulture);
        cupon.FechaInicio = fechaEmision;
        cupon.IdEstadoCupon = idEstadoActivo;

        await _dataContext.SaveChangesAsync();
    }

    public async Task CancelarReserva(Cupon cupon)
    {
        int idEstadoCancelado = await _dataContext.EstadosCupon
            .Where(estado => estado.Nombre == "Cancelado")
            .Select(estado => estado.Id)
            .SingleAsync();

        cupon.IdEstadoCupon = idEstadoCancelado;

        await _dataContext.SaveChangesAsync();
    }

    public Task<Cupon?> BuscarDelSocio(int idSocio, int idCupon)
    {
        return _dataContext.Cupones
            .AsNoTracking()
            .Include(cupon => cupon.EstadoCupon)
            .SingleOrDefaultAsync(cupon =>
                cupon.Id == idCupon && cupon.Membresia.IdSocio == idSocio);
    }

    public async Task GuardarInicioEmision(Cupon cupon, DateTime fechaEmision)
    {
        cupon.FechaInicio = fechaEmision;
        await _dataContext.SaveChangesAsync();
    }

    public async Task ConfirmarEmisionPendiente(int idCupon, long idTiendaNube)
    {
        int idEstadoActivo = await _dataContext.EstadosCupon
            .Where(estado => estado.Nombre == "Activo")
            .Select(estado => estado.Id)
            .SingleAsync();

        string idExterno = idTiendaNube.ToString(CultureInfo.InvariantCulture);

        await _dataContext.Cupones
            .Where(cupon => cupon.Id == idCupon &&
                            cupon.EstadoCupon.Nombre == "PendienteEmision")
            .ExecuteUpdateAsync(cambios => cambios
                .SetProperty(cupon => cupon.IdTiendaNube, idExterno)
                .SetProperty(cupon => cupon.IdEstadoCupon, idEstadoActivo));
    }

    public async Task CancelarCuponActivo(int idCupon)
    {
        int idEstadoCancelado = await _dataContext.EstadosCupon
            .Where(estado => estado.Nombre == "Cancelado")
            .Select(estado => estado.Id)
            .SingleAsync();

        await _dataContext.Cupones
            .Where(cupon => cupon.Id == idCupon &&
                            cupon.EstadoCupon.Nombre == "Activo")
            .ExecuteUpdateAsync(cambios => cambios
                .SetProperty(cupon => cupon.IdEstadoCupon, idEstadoCancelado));
    }

    public Task<List<Cupon>> BuscarActivosVigentesDelSocio(int idSocio, DateTime ahora)
    {
        return _dataContext.Cupones
            .AsNoTracking()
            .Where(cupon => cupon.Membresia.IdSocio == idSocio &&
                            cupon.EstadoCupon.Nombre == "Activo" &&
                            cupon.FechaFin > ahora &&
                            cupon.IdTiendaNube != null)
            .ToListAsync();
    }

    public async Task MarcarComoUtilizados(List<int> idsCupones, DateTime fechaUso)
    {
        int idEstadoUtilizado = await _dataContext.EstadosCupon
            .Where(estado => estado.Nombre == "Utilizado")
            .Select(estado => estado.Id)
            .SingleAsync();

        await _dataContext.Cupones
            .Where(cupon => idsCupones.Contains(cupon.Id) &&
                            cupon.EstadoCupon.Nombre == "Activo")
            .ExecuteUpdateAsync(cambios => cambios
                .SetProperty(cupon => cupon.IdEstadoCupon, idEstadoUtilizado)
                .SetProperty(cupon => cupon.FechaUso, (DateTime?)fechaUso));
    }

    public Task<List<SocioConCuponesResponse>> ListarSociosConCupones()
    {
        return _dataContext.Socios
            .AsNoTracking()
            .Where(socio => _dataContext.Cupones.Any(cupon => cupon.Membresia.IdSocio == socio.Id))
            .OrderBy(socio => socio.NumSocio)
            .Select(socio => new SocioConCuponesResponse(socio.Id, socio.NumSocio))
            .ToListAsync();
    }

    public async Task<CuponesAdministracionResponse?> ObtenerHistorial(int idSocio)
    {
        string? numSocio = await _dataContext.Socios
            .AsNoTracking()
            .Where(socio => socio.Id == idSocio)
            .Select(socio => socio.NumSocio)
            .SingleOrDefaultAsync();

        if (numSocio is null)
        {
            return null;
        }

        var cupones = await _dataContext.Cupones
            .AsNoTracking()
            .Where(cupon => cupon.Membresia.IdSocio == idSocio)
            .OrderByDescending(cupon => cupon.Id)
            .Select(cupon => new
            {
                cupon.Id,
                cupon.Codigo,
                cupon.Monto,
                cupon.FechaInicio,
                cupon.FechaFin,
                cupon.IdTiendaNube,
                Estado = cupon.EstadoCupon.Nombre
            })
            .ToListAsync();

        DateTime ahora = DateTime.UtcNow;

        List<CuponAdministracionResponse> historial = cupones.Select(cupon =>
        {
            string estado = cupon.Estado;
            if (estado == "Activo" && cupon.FechaFin <= ahora)
            {
                estado = "Vencido";
            }

            bool puedeCancelar = estado == "Activo" &&
                long.TryParse(cupon.IdTiendaNube, out long idTiendaNube) &&
                idTiendaNube > 0;

            return new CuponAdministracionResponse(
                cupon.Id,
                cupon.IdTiendaNube is null ? null : cupon.Codigo,
                cupon.Monto,
                cupon.FechaInicio,
                cupon.FechaFin,
                estado,
                puedeCancelar);
        }).ToList();

        return new CuponesAdministracionResponse(numSocio, historial);
    }

    public async Task<CuponeraSocioResponse> ObtenerCuponera(int idSocio)
    {
        DateTime ahora = DateTime.UtcNow;

        var membresia = await _dataContext.Membresias
            .AsNoTracking()
            .Where(membresia => membresia.IdSocio == idSocio &&
                                membresia.FechaCancelacion == null &&
                                membresia.FechaInicio <= ahora &&
                                ahora < membresia.FechaFin)
            .OrderByDescending(membresia => membresia.FechaFin)
            .Select(membresia => new { membresia.Id, membresia.MontoMensualCupones })
            .FirstOrDefaultAsync();

        var cupones = await _dataContext.Cupones
            .AsNoTracking()
            .Where(cupon => cupon.Membresia.IdSocio == idSocio)
            .OrderByDescending(cupon => cupon.Id)
            .Select(cupon => new
            {
                cupon.Id,
                cupon.IdMembresia,
                cupon.IdTiendaNube,
                cupon.Codigo,
                cupon.Monto,
                cupon.FechaFin,
                Estado = cupon.EstadoCupon.Nombre
            })
            .ToListAsync();

        decimal saldoDisponible = 0;

        if (membresia is not null)
        {
            long montoComprometido = cupones
                .Where(cupon => cupon.IdMembresia == membresia.Id &&
                                EstadosQueConsumenSaldo.Contains(cupon.Estado))
                .Sum(cupon => (long)cupon.Monto);

            saldoDisponible = Math.Max(0m, (decimal)membresia.MontoMensualCupones - montoComprometido);
        }

        List<CuponSocioResponse> listado = cupones.Select(cupon =>
        {
            string estado = cupon.Estado;
            if (estado == "Activo" && cupon.FechaFin <= ahora)
            {
                estado = "Vencido";
            }

            bool activo = estado == "Activo";

            return new CuponSocioResponse(
                cupon.Id,
                activo ? cupon.Codigo : null,
                cupon.Monto,
                estado,
                activo && long.TryParse(cupon.IdTiendaNube, out long idTiendaNube) &&
                          idTiendaNube > 0);
        }).ToList();

        return new CuponeraSocioResponse(saldoDisponible, listado);
    }

    private static bool EsConflictoDeSerializacion(Exception error)
    {
        PostgresException? errorPostgres =
            error as PostgresException ?? error.InnerException as PostgresException;

        return errorPostgres?.SqlState == PostgresErrorCodes.SerializationFailure;
    }
}
