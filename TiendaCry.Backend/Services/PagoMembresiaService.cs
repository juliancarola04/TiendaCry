using System.Globalization;
using MercadoPago.Client;
using MercadoPago.Client.Order;
using MercadoPago.Error;
using MercadoPago.Http;
using MercadoPago.Resource.Order;
using Microsoft.Extensions.Options;
using TiendaCry.Backend.Excepciones;
using TiendaCry.Backend.Models;
using TiendaCry.Backend.Options;
using TiendaCry.Backend.Repositories;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Backend.Services;

public class PagoMembresiaService
{
    private readonly ISocioRepository _socioRepository;
    private readonly IPagoMembresiaRepository _pagoRepository;
    private readonly IHttpClientFactory _clientes;
    private readonly IOptions<MercadoPagoSettings> _opciones;
    private readonly ILogger<PagoMembresiaService> _logger;

    public PagoMembresiaService(
        ISocioRepository socioRepository,
        IPagoMembresiaRepository pagoRepository,
        IHttpClientFactory clientes,
        IOptions<MercadoPagoSettings> opciones,
        ILogger<PagoMembresiaService> logger)
    {
        _socioRepository = socioRepository;
        _pagoRepository = pagoRepository;
        _clientes = clientes;
        _opciones = opciones;
        _logger = logger;
    }

    public decimal ObtenerPrecio() => ObtenerConfiguracion().PrecioMembresia;

    public async Task<EstadoMembresiaSocioResponse> ObtenerEstadoMembresia(int idUsuario)
    {
        Socio? socio = await _socioRepository.BuscarPorUsuario(idUsuario);

        if (socio == null)
        {
            throw new SinPermisoException("El usuario no está registrado como socio.");
        }

        Membresia? membresia = await _pagoRepository.BuscarMembresiaVigente(
            socio.Id, DateTime.UtcNow);

        if (membresia != null)
        {
            return new EstadoMembresiaSocioResponse(
                membresia.FechaFin, membresia.MontoMensualCupones, false);
        }

        PagoMembresiaMercadoPago? pago = await _pagoRepository.BuscarAbierto(socio.Id);
        string? idOrden = pago?.IdOrdenMP;

        if (string.IsNullOrWhiteSpace(idOrden))
        {
            return new EstadoMembresiaSocioResponse(null, null, false);
        }

        MercadoPagoSettings configuracion = ObtenerConfiguracion();
        using HttpClient httpClient = _clientes.CreateClient("MercadoPago");
        var cliente = new OrderClient(new DefaultHttpClient(httpClient));
        var opciones = new RequestOptions { AccessToken = configuracion.AccessToken };
        Order orden = await cliente.GetAsync(idOrden, opciones);

        bool pagoEnConfirmacion = orden.Status == "processing" ||
            (orden.Status == "processed" && orden.StatusDetail == "accredited");

        return new EstadoMembresiaSocioResponse(null, null, pagoEnConfirmacion);
    }

    public async Task<CheckoutMembresiaResponse?> CrearOrden(int idUsuario, Guid intento)
    {
        var configuracion = ObtenerConfiguracion();
        var socio = await _socioRepository.BuscarPorUsuario(idUsuario);

        if (socio is null)
            throw new SinPermisoException("El usuario no está registrado como socio.");

        DateTime? vencimiento = await _pagoRepository.ObtenerVencimientoVigente(socio.Id, DateTime.UtcNow);

        if (vencimiento.HasValue)
        {
            throw new OrdenMembresiaEnConflictoException(
                "Tu membresía sigue activa. Podés renovarla cuando venza.");
        }

        string referencia = $"membresia_{socio.Id}_{intento:N}";
        using HttpClient httpClient = _clientes.CreateClient("MercadoPago");
        var cliente = new OrderClient(new DefaultHttpClient(httpClient));
        string accessToken = configuracion.AccessToken;

        try
        {
            PagoMembresiaMercadoPago? pagoAnterior = await _pagoRepository.BuscarAbierto(socio.Id);

            if (pagoAnterior != null)
            {
                string? idOrdenAnterior = pagoAnterior.IdOrdenMP;

                if (idOrdenAnterior == null)
                {
                    return await CrearOrdenEnMercadoPago(cliente, accessToken, pagoAnterior, socio.Usuario.Email);
                }

                if (pagoAnterior.ExternalReferenceMP == referencia)
                {
                    string estado = await ConsultarEstado(cliente, accessToken, idOrdenAnterior);
                    string? enlace = pagoAnterior.CheckoutUrl;

                    if (estado == "created" && enlace != null)
                    {
                        return new CheckoutMembresiaResponse(idOrdenAnterior, enlace);
                    }

                    throw new OrdenMembresiaEnConflictoException(
                        "El estado de la orden cambió. Volvé a tocar Pagar para actualizarlo.");
                }
            }

            if (await _pagoRepository.ExisteReferencia(referencia))
            {
                throw new OrdenMembresiaEnConflictoException(
                    "La solicitud anterior ya se procesó. Volvé a tocar Pagar.");
            }

            int idEstadoPendiente = await _pagoRepository.ObtenerIdEstado("Pendiente");

            if (pagoAnterior != null)
            {
                await CerrarOrdenAnterior(cliente, accessToken, pagoAnterior);
            }

            var pago = new PagoMembresiaMercadoPago
            {
                IdSocio = socio.Id,
                IdEstadoPagoMembresia = idEstadoPendiente,
                Monto = configuracion.PrecioMembresia,
                ExternalReferenceMP = referencia,
                FechaCreacion = DateTime.UtcNow
            };

            await _pagoRepository.Crear(pago);

            return await CrearOrdenEnMercadoPago(cliente, accessToken, pago, socio.Usuario.Email);
        }
        catch (MercadoPagoApiException e)
        {
            _logger.LogWarning("Mercado Pago devolvió HTTP {StatusCode}.", e.StatusCode);
            return null;
        }
        catch (Exception e) when (
            e is HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning("Falló la comunicación con Mercado Pago ({Tipo}).", e.GetType().Name);
            return null;
        }
    }

    private async Task CerrarOrdenAnterior(
        OrderClient cliente, string accessToken, PagoMembresiaMercadoPago pago)
    {
        string? idOrden = pago.IdOrdenMP;

        if (idOrden == null)
        {
            throw new OrdenMembresiaEnConflictoException(
                "Todavía no se pudo identificar la orden anterior.");
        }

        string estado = await ConsultarEstado(cliente, accessToken, idOrden);

        if (estado == "created" || estado == "action_required")
        {
            var opciones = new RequestOptions { AccessToken = accessToken };
            opciones.CustomHeaders.Add("X-Idempotency-Key", $"cancelar_{pago.ExternalReferenceMP}");

            try
            {
                await cliente.CancelAsync(idOrden, opciones);
            }
            catch (MercadoPagoApiException e)
            {
                _logger.LogWarning(
                    "Mercado Pago rechazó la cancelación con HTTP {StatusCode}.",
                    e.StatusCode);
            }

            estado = await ConsultarEstado(cliente, accessToken, idOrden);
        }

        if (estado == "processed")
        {
            throw new OrdenMembresiaEnConflictoException(
                "Mercado Pago ya procesó la orden anterior.");
        }

        if (estado == "processing")
        {
            throw new OrdenMembresiaEnConflictoException(
                "El pago anterior se está procesando. Volvé a consultar más tarde.");
        }

        if (estado != "canceled")
        {
            throw new OrdenMembresiaEnConflictoException(
                "Todavía no se pudo confirmar el cierre de la orden anterior.");
        }

        pago.IdEstadoPagoMembresia = await _pagoRepository.ObtenerIdEstado("Cancelado");
        pago.FechaCierre = DateTime.UtcNow;
        await _pagoRepository.GuardarCambios();
    }

    private static async Task<string> ConsultarEstado(
        OrderClient cliente, string accessToken, string idOrden)
    {
        var opciones = new RequestOptions { AccessToken = accessToken };
        Order orden = await cliente.GetAsync(idOrden, opciones);
        return orden.Status;
    }

    private async Task<CheckoutMembresiaResponse?> CrearOrdenEnMercadoPago(
        OrderClient cliente, string accessToken, PagoMembresiaMercadoPago pago, string email)
    {
        string monto = pago.Monto.ToString("0.00", CultureInfo.InvariantCulture);

        var solicitud = new OrderCreateRequest
        {
            Type = "online",
            TotalAmount = monto,
            ExternalReference = pago.ExternalReferenceMP,
            ProcessingMode = "manual",
            CaptureMode = "automatic_async",
            Payer = new OrderPayerRequest { Email = email },
            Items =
            [
                new OrderItemsRequest
                {
                    Title = "Membresía TiendaCry",
                    Quantity = 1,
                    UnitPrice = monto
                }
            ],
            Config = new OrderConfigRequest
            {
                PaymentMethod = new OrderPaymentMethodConfigRequest
                {
                    NotAllowedTypes = ["ticket"],
                    MaxInstallments = 1
                },
                Online = new OrderOnlineConfigRequest
                {
                    SuccessUrl = "tiendacry://pagos/retorno",
                    AutoReturn = "approved"
                }
            }
        };

        var opciones = new RequestOptions { AccessToken = accessToken };
        opciones.CustomHeaders.Add("X-Idempotency-Key", pago.ExternalReferenceMP);
        Order orden = await cliente.CreateAsync(solicitud, opciones);

        if (string.IsNullOrWhiteSpace(orden.Id) ||
            orden.Id.StartsWith("ORDTST", StringComparison.Ordinal) ||
            !Uri.TryCreate(orden.CheckoutUrl, UriKind.Absolute, out Uri? checkout) ||
            checkout.Scheme != Uri.UriSchemeHttps ||
            checkout.Host != "www.mercadopago.com.ar")
        {
            _logger.LogWarning("Mercado Pago no devolvió una orden de producción con un enlace válido.");
            return null;
        }

        pago.IdOrdenMP = orden.Id;
        pago.CheckoutUrl = checkout.AbsoluteUri;
        await _pagoRepository.GuardarCambios();

        return new CheckoutMembresiaResponse(orden.Id, checkout.AbsoluteUri);
    }

    private MercadoPagoSettings ObtenerConfiguracion()
    {
        try
        {
            return _opciones.Value;
        }
        catch (Exception e) when (e is OptionsValidationException or InvalidOperationException)
        {
            _logger.LogWarning("La configuración de Mercado Pago falta o es inválida.");
            throw new PagoMembresiaNoDisponibleException();
        }
    }
}
