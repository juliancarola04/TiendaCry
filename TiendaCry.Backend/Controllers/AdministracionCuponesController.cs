using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Repositories;
using TiendaCry.Backend.Services;
using TiendaCry.Shared.Auth;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Controllers;

[ApiController]
[Route("api/administracion/cupones/socios")]
[Authorize(Roles = RolesUsuario.AdministradorTiendaCry)]
public class AdministracionCuponesController : ControllerBase
{
    private readonly CuponService _cuponService;
    private readonly IUsuarioRepository _usuarioRepository;

    public AdministracionCuponesController(
        CuponService cuponService, IUsuarioRepository usuarioRepository)
    {
        _cuponService = cuponService;
        _usuarioRepository = usuarioRepository;
    }

    [HttpGet]
    public async Task<IActionResult> ListarSocios()
    {
        IActionResult? error = await ValidarAdministrador();
        if (error is not null)
        {
            return error;
        }

        return Ok(await _cuponService.ListarSociosConCupones());
    }

    [HttpGet("{idSocio:int}")]
    public async Task<IActionResult> ObtenerHistorial(int idSocio)
    {
        IActionResult? error = await ValidarAdministrador();
        if (error is not null)
        {
            return error;
        }

        CuponesAdministracionResponse? historial = await _cuponService.ObtenerHistorial(idSocio);
        if (historial is null)
        {
            return NotFound("No se encontró el socio.");
        }

        return Ok(historial);
    }

    [HttpDelete("{idSocio:int}/{idCupon:int}")]
    public async Task<IActionResult> Cancelar(int idSocio, int idCupon)
    {
        IActionResult? error = await ValidarAdministrador();
        if (error is not null)
        {
            return error;
        }

        try
        {
            if (!await _cuponService.Cancelar(idSocio, idCupon))
            {
                return NotFound("No se encontró el cupón del socio.");
            }

            return NoContent();
        }
        catch (EmisionCuponException e)
        {
            return Conflict(e.Message);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException
                                      or JsonException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "No se pudo confirmar la baja del cupón en Tiendanube.");
        }
    }

    private async Task<IActionResult?> ValidarAdministrador()
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        Usuario? usuario = await _usuarioRepository.BuscarPorId(idUsuario);
        if (usuario is null || !await _usuarioRepository.EstaActivo(idUsuario))
        {
            return Unauthorized();
        }

        if (!usuario.EsAdministradorTiendaCry ||
            !usuario.EmailVerificado ||
            usuario.DebeCambiarContrasena)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        return null;
    }
}
