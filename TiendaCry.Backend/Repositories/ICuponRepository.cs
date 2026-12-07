using TiendaCry.Backend.Models;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Repositories;

public interface ICuponRepository
{
    Task<Cupon> Reservar(int idSocio, string codigo, int monto);
    Task ConfirmarEmision(Cupon cupon, long idTiendaNube, DateTime fechaEmision);
    Task CancelarReserva(Cupon cupon);
    Task<Cupon?> BuscarDelSocio(int idSocio, int idCupon);
    Task GuardarInicioEmision(Cupon cupon, DateTime fechaEmision);
    Task ConfirmarEmisionPendiente(int idCupon, long idTiendaNube);
    Task CancelarCuponActivo(int idCupon);
    Task<CuponeraSocioResponse> ObtenerCuponera(int idSocio);
    Task<List<SocioConCuponesResponse>> ListarSociosConCupones();
    Task<CuponesAdministracionResponse?> ObtenerHistorial(int idSocio);
    Task<List<Cupon>> BuscarActivosVigentesDelSocio(int idSocio, DateTime ahora);
    Task MarcarComoUtilizados(List<int> idsCupones, DateTime fechaUso);
}
