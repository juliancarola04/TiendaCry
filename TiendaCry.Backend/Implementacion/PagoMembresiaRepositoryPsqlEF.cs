using Microsoft.EntityFrameworkCore;
using TiendaCry.Backend.Data;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;

namespace TiendaCry.Backend.Implementacion;

public class PagoMembresiaRepositoryPsqlEF : IPagoMembresiaRepository
{
    private readonly DataContext _dataContext;

    public PagoMembresiaRepositoryPsqlEF(DataContext dataContext)
    {
        _dataContext = dataContext;
    }

    public async Task<PagoMembresiaMercadoPago?> BuscarAbierto(int idSocio)
    {
        return await _dataContext.PagosMembresiaMercadoPago
            .SingleOrDefaultAsync(pago => pago.IdSocio == idSocio && pago.FechaCierre == null);
    }

    public async Task<bool> ExisteReferencia(string referencia)
    {
        return await _dataContext.PagosMembresiaMercadoPago
            .AnyAsync(pago => pago.ExternalReferenceMP == referencia);
    }

    public async Task<int> ObtenerIdEstado(string nombre)
    {
        return await _dataContext.EstadosPagoMembresia
            .Where(estado => estado.Nombre == nombre)
            .Select(estado => estado.Id)
            .SingleAsync();
    }

    public async Task<bool> ExisteOrden(string idOrden)
    {
        return await _dataContext.PagosMembresiaMercadoPago
            .AnyAsync(pago => pago.IdOrdenMP == idOrden);
    }

    public async Task<Membresia?> BuscarMembresiaVigente(int idSocio, DateTime ahora)
    {
        return await _dataContext.Membresias
            .AsNoTracking()
            .Where(membresia => membresia.IdSocio == idSocio &&
                                membresia.FechaCancelacion == null &&
                                membresia.FechaInicio <= ahora &&
                                ahora < membresia.FechaFin)
            .OrderByDescending(membresia => membresia.FechaFin)
            .FirstOrDefaultAsync();
    }

    public async Task<DateTime?> ObtenerVencimientoVigente(int idSocio, DateTime ahora)
    {
        Membresia? membresia = await BuscarMembresiaVigente(idSocio, ahora);
        return membresia?.FechaFin;
    }

    public async Task<bool> ConfirmarPago(
        string idOrden, string referencia, string idPago, decimal montoPagado, int montoMensualCupones)
    {
        PagoMembresiaMercadoPago? pago = await _dataContext.PagosMembresiaMercadoPago
            .SingleOrDefaultAsync(p => p.ExternalReferenceMP == referencia &&
                                       (p.IdOrdenMP == null || p.IdOrdenMP == idOrden) &&
                                       p.Monto == montoPagado);

        if (pago == null)
        {
            return false;
        }

        if (pago.IdMembresia.HasValue)
        {
            return pago.IdOrdenMP == idOrden && pago.IdPagoMP == idPago;
        }

        if (pago.FechaCierre.HasValue || pago.FechaPago.HasValue ||
            pago.IdEstadoPagoMembresia != await ObtenerIdEstado("Pendiente"))
        {
            return false;
        }

        DateTime ahora = DateTime.UtcNow;
        DateTime? vencimiento = await ObtenerVencimientoVigente(pago.IdSocio, ahora);

        if (vencimiento.HasValue)
        {
            return false;
        }

        int idEstadoPagado = await ObtenerIdEstado("Pagado");
        var membresia = new Membresia
        {
            IdSocio = pago.IdSocio,
            FechaInicio = ahora,
            FechaFin = ahora.AddMonths(1),
            MontoMensualCupones = montoMensualCupones
        };

        _dataContext.Membresias.Add(membresia);
        pago.IdOrdenMP = idOrden;
        pago.IdPagoMP = idPago;
        pago.IdEstadoPagoMembresia = idEstadoPagado;
        pago.FechaPago = ahora;
        pago.FechaCierre = ahora;
        pago.Membresia = membresia;

        try
        {
            await _dataContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return await _dataContext.PagosMembresiaMercadoPago
                .AnyAsync(p => p.Id == pago.Id &&
                               p.IdOrdenMP == idOrden &&
                               p.IdPagoMP == idPago &&
                               p.IdMembresia != null);
        }
    }

    public async Task Crear(PagoMembresiaMercadoPago pago)
    {
        _dataContext.PagosMembresiaMercadoPago.Add(pago);
        await _dataContext.SaveChangesAsync();
    }

    public async Task GuardarCambios()
    {
        await _dataContext.SaveChangesAsync();
    }
}
