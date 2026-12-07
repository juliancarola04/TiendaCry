using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Services;
using TiendaCry.Shared.Auth;
using TiendaCry.Shared.DTO.Socio.Request;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Controllers;

[ApiController]
[Route("api/socio")]
[Authorize]
public class SocioController : ControllerBase
{
    private readonly SocioService _socioService;

    public SocioController(SocioService socioService)
    {
        _socioService = socioService;
    }

    [HttpPost("qr")]
    [Authorize(Roles = RolesUsuario.Socio)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<TokenQrResponse>> GenerarQr()
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            TokenQrResponse? qr = await _socioService.GenerarQr(idUsuario);
            if (qr is null)
            {
                return Conflict("Necesitás una membresía vigente para generar tu QR.");
            }

            return Ok(qr);
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpPost("alta")]
    public async Task<IActionResult> CrearSocio()
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);

            await _socioService.CrearSocio(idUsuario);

            return NoContent();
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpPost("cupones")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<ActionResult<GenerarCuponResponse>> GenerarCupon(GenerarCuponRequest request)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            GenerarCuponResponse response = await _socioService.GenerarCupon(idUsuario, request.Monto);

            if (response.Estado == "PendienteEmision")
            {
                return Accepted(response);
            }

            return StatusCode(StatusCodes.Status201Created, response);
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (EmisionCuponException e)
        {
            return Conflict(e.Message);
        }
        catch (Exception e) when (
            e is OptionsValidationException or EmisionCuponNoDisponibleException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable, "La emisión de cupones no está disponible.");
        }
    }

    [HttpPost("cupones/{idCupon:int}/confirmar")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<ActionResult<GenerarCuponResponse>> ConfirmarCupon(int idCupon)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            GenerarCuponResponse? response = await _socioService.ConfirmarCupon(idUsuario, idCupon);

            if (response is null)
            {
                return NotFound();
            }

            if (response.Estado == "PendienteEmision")
            {
                return Accepted(response);
            }

            return Ok(response);
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpDelete("cupones/{idCupon:int}")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<IActionResult> CancelarCupon(int idCupon)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            bool cancelado = await _socioService.CancelarCupon(idUsuario, idCupon);

            if (!cancelado)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (EmisionCuponException e)
        {
            return Conflict(e.Message);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException
                                      or System.Text.Json.JsonException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "No se pudo confirmar la baja del cupón en Tiendanube.");
        }
    }

    [HttpGet("cupones")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<ActionResult<CuponeraSocioResponse>> ObtenerCuponera()
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await _socioService.ObtenerCuponera(idUsuario));
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpGet("ubicacion")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<ActionResult<UbicacionSocioResponse>> ObtenerUbicacion()
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);

            UbicacionSocioResponse response = await _socioService.ObtenerUbicacion(idUsuario);

            return Ok(response);
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpPut("ubicacion")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<IActionResult> GuardarUbicacion(GuardarUbicacionRequest request)
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);

            await _socioService.GuardarUbicacion(idUsuario, request);

            return NoContent();
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (DatosLlegaronErradosException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("promociones")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<ActionResult<List<PromocionSocioResponse>>> ObtenerPromociones([FromQuery] bool cerca = false)
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);

            string baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            List<PromocionSocioResponse> response = await _socioService.ObtenerPromociones(idUsuario, cerca, baseUrl);

            return Ok(response);
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
        catch (DatosLlegaronErradosException e)
        {
            return BadRequest(e.Message);
        }
    }

    [HttpGet("promociones/{idPromocion:int}")]
    [Authorize(Roles = RolesUsuario.Socio)]
    public async Task<ActionResult<DetallePromocionSocioResponse>> ObtenerDetalle(int idPromocion)
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);

            string baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            DetallePromocionSocioResponse? response = await _socioService.ObtenerDetalle(idUsuario, idPromocion, baseUrl);

            if (response is null)
            {
                return NotFound("La promoción no existe o ya no está vigente.");
            }

            return Ok(response);
        }
        catch (CredencialesInvalidasException)
        {
            return Unauthorized();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }
}
