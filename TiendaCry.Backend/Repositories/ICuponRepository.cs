using TiendaCry.Backend.Models;

namespace TiendaCry.Backend.Repositories;

public interface ICuponRepository
{
    Task<Cupon> Reservar(int idSocio, string codigo, int monto);
    Task ConfirmarEmision(Cupon cupon, long idTiendaNube, DateTime fechaEmision);
    Task CancelarReserva(Cupon cupon);
}
