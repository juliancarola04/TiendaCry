using TiendaCry.Backend.Models;

namespace TiendaCry.Backend.Repositories;

public interface ITokenQrRepository
{
    Task<Membresia?> BuscarMembresiaVigente(int idSocio, DateTime ahora);
    Task Guardar(TokenQR tokenQr);
    Task<bool> RegistrarCanje(string token, int idPromocion, int idUsuarioTienda);
}
