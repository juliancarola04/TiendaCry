using TiendaCry.Backend.Excepciones;
using System.Text.Json;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Services;

public class CuponService
{
    private readonly ICuponRepository _cuponRepository;
    private readonly TiendaNubeCuponService _tiendaNubeCuponService;
    private readonly ILogger<CuponService> _logger;

    public CuponService(
        ICuponRepository cuponRepository,
        TiendaNubeCuponService tiendaNubeCuponService,
        ILogger<CuponService> logger)
    {
        _cuponRepository = cuponRepository;
        _tiendaNubeCuponService = tiendaNubeCuponService;
        _logger = logger;
    }

    public Task<List<SocioConCuponesResponse>> ListarSociosConCupones()
    {
        return _cuponRepository.ListarSociosConCupones();
    }

    public Task<CuponesAdministracionResponse?> ObtenerHistorial(int idSocio)
    {
        return _cuponRepository.ObtenerHistorial(idSocio);
    }

    public async Task CancelarActivosDelSocio(int idSocio)
    {
        List<Cupon> cupones = await _cuponRepository.BuscarActivosVigentesDelSocio(
            idSocio, DateTime.UtcNow);

        foreach (Cupon cupon in cupones)
        {
            try
            {
                await Cancelar(idSocio, cupon.Id);
            }
            catch (EmisionCuponException e)
            {
                _logger.LogInformation(
                    "El cupón {IdCupon} conservó su estado durante la baja del socio {IdSocio}: {Motivo}",
                    cupon.Id, idSocio, e.Message);
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException
                                          or JsonException)
            {
                _logger.LogWarning(
                    e, "No se pudo confirmar la baja del cupón {IdCupon} del socio {IdSocio}.",
                    cupon.Id, idSocio);
            }
        }
    }

    public async Task<bool> Cancelar(int idSocio, int idCupon)
    {
        Cupon? cupon = await _cuponRepository.BuscarDelSocio(idSocio, idCupon);

        if (cupon is null)
        {
            return false;
        }

        if (cupon.EstadoCupon.Nombre == "Cancelado")
        {
            return true;
        }

        if (cupon.EstadoCupon.Nombre != "Activo" ||
            cupon.FechaFin <= DateTime.UtcNow ||
            !long.TryParse(cupon.IdTiendaNube, out long idTiendaNube) ||
            idTiendaNube <= 0)
        {
            throw new EmisionCuponException("Este cupón no se puede cancelar.");
        }

        if (!await _tiendaNubeCuponService.CuponSinUso(idTiendaNube))
        {
            throw new EmisionCuponException("No se pudo verificar que el cupón esté sin uso.");
        }

        await _tiendaNubeCuponService.EliminarCupon(idTiendaNube);
        await _cuponRepository.CancelarCuponActivo(cupon.Id);

        return true;
    }
}
