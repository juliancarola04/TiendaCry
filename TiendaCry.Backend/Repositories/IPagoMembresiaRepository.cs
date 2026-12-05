using TiendaCry.Backend.Models;

namespace TiendaCry.Backend.Repositories;

public interface IPagoMembresiaRepository
{
    Task<PagoMembresiaMercadoPago?> BuscarAbierto(int idSocio);
    Task<bool> ExisteReferencia(string referencia);
    Task<bool> ExisteOrden(string idOrden);
    Task<Membresia?> BuscarMembresiaVigente(int idSocio, DateTime ahora);
    Task<DateTime?> ObtenerVencimientoVigente(int idSocio, DateTime ahora);
    Task<bool> ConfirmarPago(
        string idOrden, string referencia, string idPago, decimal montoPagado, int montoMensualCupones);
    Task<int> ObtenerIdEstado(string nombre);
    Task Crear(PagoMembresiaMercadoPago pago);
    Task GuardarCambios();
}
