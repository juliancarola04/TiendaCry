using MercadoPago.Error;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Services;
using TiendaCry.Shared.Auth;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Controllers;

[ApiController]
[Route("api/socio/membresia/checkout")]
[Authorize(Roles = RolesUsuario.Socio)]
public class PagoMembresiaController : ControllerBase
{
    private readonly PagoMembresiaService _pagoMembresiaService;

    public PagoMembresiaController(PagoMembresiaService pagoMembresiaService)
    {
        _pagoMembresiaService = pagoMembresiaService;
    }

    [HttpGet]
    public ActionResult<decimal> ObtenerPrecio()
    {
        try
        {
            return Ok(_pagoMembresiaService.ObtenerPrecio());
        }
        catch (PagoMembresiaNoDisponibleException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpGet("/api/socio/membresia")]
    public async Task<ActionResult<EstadoMembresiaSocioResponse>> ObtenerEstadoMembresia()
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await _pagoMembresiaService.ObtenerEstadoMembresia(idUsuario));
        }
        catch (SinPermisoException)
        {
            return Forbid();
        }
        catch (PagoMembresiaNoDisponibleException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception e) when (
            e is MercadoPagoApiException or HttpRequestException or OperationCanceledException)
        {
            return StatusCode(StatusCodes.Status502BadGateway);
        }
    }

    [HttpPost("{intento:guid}")]
    public async Task<ActionResult<CheckoutMembresiaResponse>> CrearOrden(Guid intento)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
            return Unauthorized();

        try
        {
            var checkout = await _pagoMembresiaService.CrearOrden(idUsuario, intento);
            return checkout is null ? StatusCode(StatusCodes.Status502BadGateway) : Ok(checkout);
        }
        catch (SinPermisoException)
        {
            return Forbid();
        }
        catch (OrdenMembresiaEnConflictoException e)
        {
            return Conflict(e.Message);
        }
        catch (PagoMembresiaNoDisponibleException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
