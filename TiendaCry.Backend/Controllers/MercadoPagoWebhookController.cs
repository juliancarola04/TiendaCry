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
    private readonly ILogger<MercadoPagoWebhookController> _logger;

    public MercadoPagoWebhookController(
        MercadoPagoWebhookService webhookService,
        IOptions<MercadoPagoSettings> opciones,
        ILogger<MercadoPagoWebhookController> logger)
    {
        _webhookService = webhookService;
        _opciones = opciones;
        _logger = logger;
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

        string firma = Request.Headers["x-signature"].ToString();
        string idSolicitud = Request.Headers["x-request-id"].ToString();

        try
        {
            ValidarFirma(firma, idSolicitud, idOrden, configuracion.WebhookSecret);
        }
        catch (InvalidWebhookSignatureException e)
        {
            _logger.LogWarning(
                "Firma de webhook de Mercado Pago rechazada. Motivo: {Motivo}. " +
                "Orden: {IdOrden}. Solicitud: {IdSolicitud}. " +
                "Firma presente: {FirmaPresente}. ID de solicitud presente: {IdSolicitudPresente}.",
                e.Reason,
                idOrden,
                idSolicitud,
                !string.IsNullOrWhiteSpace(firma),
                !string.IsNullOrWhiteSpace(idSolicitud));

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

    private void ValidarFirma(string firma, string idSolicitud, string idOrden, string secreto)
    {
        string idNormalizado = idOrden.ToLowerInvariant();

        try
        {
            WebhookSignatureValidator.Validate(firma, idSolicitud, idOrden, secreto);
        }
        catch (InvalidWebhookSignatureException e) when (
            e.Reason == SignatureFailureReason.SignatureMismatch &&
            idOrden != idNormalizado)
        {
            WebhookSignatureValidator.Validate(firma, idSolicitud, idNormalizado, secreto);

            _logger.LogInformation(
                "Firma de Mercado Pago validada con el ID en minúsculas. Orden: {IdOrden}. Solicitud: {IdSolicitud}.",
                idOrden,
                idSolicitud);
        }
    }
}
