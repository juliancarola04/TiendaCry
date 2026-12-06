using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TiendaCry.Backend.Data;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;

namespace TiendaCry.Backend.Implementacion;

public class CuponRepositoryPsqlEF : ICuponRepository
{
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

        string[] estadosQueConsumenSaldo = ["PendienteEmision", "Activo", "Utilizado"];

        long montoComprometido = await _dataContext.Cupones
            .Where(cupon => cupon.IdMembresia == membresia.Id &&
                            estadosQueConsumenSaldo.Contains(cupon.EstadoCupon.Nombre))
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

    private static bool EsConflictoDeSerializacion(Exception error)
    {
        PostgresException? errorPostgres =
            error as PostgresException ?? error.InnerException as PostgresException;

        return errorPostgres?.SqlState == PostgresErrorCodes.SerializationFailure;
    }
}
