using System.Net;
using System.Net.Http.Json;
using TiendaCry.Shared.DTO.Socio.Request;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Mobile.Services;

public class SocioService
{
    private readonly AutenticacionService _autenticacionService;

    public SocioService(AutenticacionService autenticacionService)
    {
        _autenticacionService = autenticacionService;
    }

    public async Task CrearSocio()
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(() => new HttpRequestMessage(HttpMethod.Post, "api/socio/alta"));

        await ComprobarRespuesta(respuesta);
    }

    public async Task<UbicacionSocioResponse> ObtenerUbicacion()
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(() => new HttpRequestMessage(HttpMethod.Get, "api/socio/ubicacion"));

        await ComprobarRespuesta(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<UbicacionSocioResponse>()
            ?? throw new InvalidOperationException("No se pudo obtener tu ubicación.");
    }

    public async Task GuardarUbicacion(GuardarUbicacionRequest request)
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(() => new HttpRequestMessage(HttpMethod.Put, "api/socio/ubicacion")
        {
            Content = JsonContent.Create(request)
        });

        await ComprobarRespuesta(respuesta);
    }

    public async Task<List<PromocionSocioResponse>> ObtenerPromociones(bool cerca)
    {
        string ruta = "api/socio/promociones";

        if (cerca)
        {
            ruta += "?cerca=true";
        }

        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(() => new HttpRequestMessage(HttpMethod.Get, ruta));

        await ComprobarRespuesta(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<List<PromocionSocioResponse>>()
            ?? throw new InvalidOperationException("No se pudieron obtener las promociones.");
    }

    public async Task<DetallePromocionSocioResponse> ObtenerDetalle(int idPromocion)
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(() => new HttpRequestMessage(HttpMethod.Get, $"api/socio/promociones/{idPromocion}"));

        await ComprobarRespuesta(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<DetallePromocionSocioResponse>()
            ?? throw new InvalidOperationException("No se pudo obtener la promoción.");
    }

    public async Task<EstadoMembresiaSocioResponse> ObtenerEstadoMembresia()
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Get, "api/socio/membresia"));

        await ComprobarRespuesta(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<EstadoMembresiaSocioResponse>()
            ?? throw new InvalidOperationException("No se recibió el estado de la membresía.");
    }

    public async Task<decimal> ObtenerPrecioMembresia()
    {
        using var respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Get, "api/socio/membresia/checkout"));
        await ComprobarRespuesta(respuesta);
        return await respuesta.Content.ReadFromJsonAsync<decimal>();
    }

    public async Task<CheckoutMembresiaResponse> CrearCheckoutMembresia(Guid intento)
    {
        using var respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Post, $"api/socio/membresia/checkout/{intento:D}"));

        if (respuesta.StatusCode == HttpStatusCode.Conflict)
        {
            string mensaje = await respuesta.Content.ReadAsStringAsync();
            throw new HttpRequestException(mensaje, null, HttpStatusCode.Conflict);
        }

        await ComprobarRespuesta(respuesta);
        return await respuesta.Content.ReadFromJsonAsync<CheckoutMembresiaResponse>()
            ?? throw new InvalidOperationException("No se recibió el enlace de pago.");
    }

    public async Task<TokenQrResponse> GenerarQr()
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Post, "api/socio/qr"));

        if (respuesta.StatusCode == HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException("Necesitás una membresía vigente para generar tu QR.");
        }

        await ComprobarRespuesta(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<TokenQrResponse>()
            ?? throw new InvalidOperationException("No se pudo leer el QR.");
    }

    public async Task<CuponeraSocioResponse> ObtenerCuponera()
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Get, "api/socio/cupones"));

        await ComprobarRespuesta(respuesta);

        return await respuesta.Content.ReadFromJsonAsync<CuponeraSocioResponse>()
            ?? throw new InvalidOperationException("No se pudo leer el listado de cupones.");
    }

    public async Task GenerarCupon(int monto)
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Post, "api/socio/cupones")
            {
                Content = JsonContent.Create(new { monto })
            });

        await ComprobarRespuestaCupon(respuesta);
    }

    public async Task ConfirmarCupon(int idCupon)
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Post, $"api/socio/cupones/{idCupon}/confirmar"));

        await ComprobarRespuestaCupon(respuesta);
    }

    public async Task CancelarCupon(int idCupon)
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Delete, $"api/socio/cupones/{idCupon}"));

        await ComprobarRespuestaCupon(respuesta);
    }

    private async Task ComprobarRespuestaCupon(HttpResponseMessage respuesta)
    {
        if (respuesta.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.ServiceUnavailable)
        {
            string mensaje = await respuesta.Content.ReadAsStringAsync();
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(mensaje)
                ? "No se pudo completar la operación con el cupón."
                : mensaje);
        }

        await ComprobarRespuesta(respuesta);
    }

    private async Task ComprobarRespuesta(HttpResponseMessage respuesta)
    {
        if (respuesta.StatusCode == HttpStatusCode.BadRequest || respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            string mensaje = await respuesta.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(mensaje))
            {
                mensaje = "No se pudo completar la solicitud.";
            }

            throw new InvalidOperationException(mensaje);
        }

        respuesta.EnsureSuccessStatusCode();
    }
}
