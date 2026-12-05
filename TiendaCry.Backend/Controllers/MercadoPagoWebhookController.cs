using MercadoPago.Error;
using MercadoPago.Webhook;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TiendaCry.Backend.Options;
using TiendaCry.Backend.Services;

namespace TiendaCry.Backend.Controllers;

[ApiController]
[Route("api/mercadopago/webhook")]
[AllowAnonymous]
public class MercadoPagoWebhookController : ControllerBase
{
    private readonly MercadoPagoWebhookService _webhookService;
    private readonly IOptions<MercadoPagoSettings> _opciones;

    public MercadoPagoWebhookController(
        MercadoPagoWebhookService webhookService,
        IOptions<MercadoPagoSettings> opciones)
    {
        _webhookService = webhookService;
        _opciones = opciones;
    }

    [HttpPost]
    public async Task<IActionResult> Recibir()
    {
        MercadoPagoSettings configuracion = _opciones.Value;
        int? montoMensualCupones = configuracion.MontoMensualCupones;

        if (string.IsNullOrWhiteSpace(configuracion.WebhookSecret) ||
            string.IsNullOrWhiteSpace(configuracion.AccessToken) ||
            !montoMensualCupones.HasValue ||
            montoMensualCupones.Value < 0)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        string idOrden = Request.Query["data.id"].ToString();

        if (string.IsNullOrWhiteSpace(idOrden))
        {
            return BadRequest();
        }

        try
        {
            WebhookSignatureValidator.Validate(
                Request.Headers["x-signature"].ToString(),
                Request.Headers["x-request-id"].ToString(),
                idOrden,
                configuracion.WebhookSecret);
        }
        catch (InvalidWebhookSignatureException)
        {
            return Unauthorized();
        }

        if (Request.Query["type"].ToString() != "order")
        {
            return Ok();
        }

        await _webhookService.ProcesarOrden(
            idOrden, configuracion.AccessToken, montoMensualCupones.Value);

        return Ok();
    }
}
