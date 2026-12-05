using System.Globalization;
using MercadoPago.Client;
using MercadoPago.Client.Order;
using MercadoPago.Error;
using MercadoPago.Http;
using MercadoPago.Resource.Order;
using TiendaCry.Backend.Repositories;

namespace TiendaCry.Backend.Services;

public class MercadoPagoWebhookService
{
    private readonly IHttpClientFactory _clientes;
    private readonly IPagoMembresiaRepository _pagoRepository;
    private readonly ILogger<MercadoPagoWebhookService> _logger;

    public MercadoPagoWebhookService(
        IHttpClientFactory clientes,
        IPagoMembresiaRepository pagoRepository,
        ILogger<MercadoPagoWebhookService> logger)
    {
        _clientes = clientes;
        _pagoRepository = pagoRepository;
        _logger = logger;
    }

    public async Task ProcesarOrden(
        string idOrden, string accessToken, int montoMensualCupones)
    {
        using HttpClient httpClient = _clientes.CreateClient("MercadoPago");
        var cliente = new OrderClient(new DefaultHttpClient(httpClient));
        var opciones = new RequestOptions { AccessToken = accessToken };

        Order orden;

        try
        {
            orden = await cliente.GetAsync(idOrden, opciones);
        }
        catch (MercadoPagoApiException e)
        {
            if (e.StatusCode == 404 && !await _pagoRepository.ExisteOrden(idOrden))
            {
                return;
            }

            throw;
        }

        if (orden.Status != "processed" || orden.StatusDetail != "accredited")
        {
            return;
        }

        string? referencia = orden.ExternalReference;

        if (orden.Id != idOrden ||
            orden.Currency != "ARS" ||
            string.IsNullOrWhiteSpace(referencia) ||
            !decimal.TryParse(orden.TotalPaidAmount, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal montoPagado))
        {
            _logger.LogWarning(
                "La orden {IdOrden} tiene datos de acreditación inválidos.", idOrden);
            return;
        }

        List<OrderPayment>? pagosAcreditados = orden.Transactions?.Payments
            ?.Where(pago => pago.Status == "processed" && pago.StatusDetail == "accredited")
            .Take(2)
            .ToList();

        if (pagosAcreditados == null || pagosAcreditados.Count != 1)
        {
            _logger.LogWarning(
                "La orden {IdOrden} no tiene un único pago acreditado.", idOrden);
            return;
        }

        string? idPago = pagosAcreditados[0].Id;

        if (string.IsNullOrWhiteSpace(idPago))
        {
            _logger.LogWarning(
                "La orden {IdOrden} no tiene identificador de pago.", idOrden);
            return;
        }

        bool aplicado = await _pagoRepository.ConfirmarPago(
            idOrden, referencia, idPago, montoPagado, montoMensualCupones);

        if (!aplicado)
        {
            _logger.LogWarning(
                "La orden {IdOrden} se acreditó en Mercado Pago y quedó sin aplicar en TiendaCry.",
                idOrden);
        }
    }
}
