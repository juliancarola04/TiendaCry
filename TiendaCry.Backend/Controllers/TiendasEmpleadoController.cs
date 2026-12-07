using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Services;
using TiendaCry.Shared.Auth;
using TiendaCry.Shared.DTO.Promocion.Request;
using TiendaCry.Shared.DTO.Promocion.Response;
using TiendaCry.Shared.DTO.Tienda.Response;

namespace TiendaCry.Backend.Controllers;

[ApiController]
[Route("api/empleado/tiendas")]
[Authorize(Roles = RolesUsuario.EmpleadoTienda)]
public class TiendasEmpleadoController : ControllerBase
{
    private readonly TiendaService _tiendaService;
    private readonly PromocionService _promocionService;

    public TiendasEmpleadoController(TiendaService tiendaService, PromocionService promocionService)
    {
        _tiendaService = tiendaService;
        _promocionService = promocionService;
    }

    [HttpGet]
    public async Task<ActionResult<List<TiendaActivaResponse>>> ObtenerTiendas()
    {
        int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);

        List<TiendaActivaResponse> response = await _tiendaService.ObtenerTiendasEmpleado(idUsuario);

        return Ok(response);
    }

    [HttpPost("{idTienda:int}/promociones/{idPromocion:int}/canjes")]
    public async Task<IActionResult> CanjearPromocion(
        int idTienda, int idPromocion, CanjearPromocionRequest request)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int idUsuario))
        {
            return Unauthorized();
        }

        try
        {
            bool? registrado = await _promocionService.Canjear(
                idTienda, idPromocion, idUsuario, request.Token);

            if (registrado is null)
            {
                return NotFound("La promoción no existe o ya no está vigente.");
            }

            if (registrado == false)
            {
                return Conflict("El QR no es válido, venció o ya fue utilizado.");
            }

            return NoContent();
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpGet("{idTienda:int}/promociones/{idPromocion:int}")]
    public async Task<ActionResult<PromocionEmpleadoResponse>> ObtenerPromocion(int idTienda, int idPromocion)
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);
            string baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            PromocionEmpleadoResponse? response = await _promocionService.ObtenerSeleccionadaParaEmpleado(idTienda, idPromocion, idUsuario, baseUrl);

            if (response is null)
            {
                return NotFound("La promoción no existe o ya no está vigente.");
            }

            return Ok(response);
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }

    [HttpGet("{idTienda:int}/promociones")]
    public async Task<ActionResult<PromocionesTiendaEmpleadoResponse>> ObtenerPromociones(int idTienda)
    {
        try
        {
            int idUsuario = Convert.ToInt32(User.FindFirst("sub")?.Value);
            string baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

            PromocionesTiendaEmpleadoResponse? response = await _promocionService.ObtenerParaEmpleado(idTienda, idUsuario, baseUrl);

            if (response is null)
            {
                return NotFound("La tienda no existe o ya no está aprobada.");
            }

            return Ok(response);
        }
        catch (SinPermisoException e)
        {
            return StatusCode(StatusCodes.Status403Forbidden, e.Message);
        }
    }
}
