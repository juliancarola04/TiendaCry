using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using TiendaCry.Backend.Options;

namespace TiendaCry.Backend.Services;

public class TiendaNubeCuponService
{
    private readonly IHttpClientFactory _clientes;
    private readonly IOptions<TiendaNubeSettings> _opciones;

    public TiendaNubeCuponService(
        IHttpClientFactory clientes,
        IOptions<TiendaNubeSettings> opciones)
    {
        _clientes = clientes;
        _opciones = opciones;
    }

    public async Task<long> CrearCupon(
        string codigo,
        int monto,
        DateTimeOffset fechaEmision,
        DateTimeOffset fechaFinMembresia)
    {
        TiendaNubeSettings configuracion = _opciones.Value;
        TimeZoneInfo zonaTienda = TimeZoneInfo.FindSystemTimeZoneById(
            "America/Argentina/Buenos_Aires");
        DateTimeOffset inicio = TimeZoneInfo.ConvertTime(fechaEmision, zonaTienda);
        DateTimeOffset fin = TimeZoneInfo.ConvertTime(fechaFinMembresia, zonaTienda);

        if (monto <= 0 || fin <= inicio)
        {
            throw new ArgumentException("El cupón debe tener un monto positivo y una vigencia válida.");
        }

        using HttpClient cliente = _clientes.CreateClient("TiendaNube");
        using var solicitud = new HttpRequestMessage(
            HttpMethod.Post, $"{configuracion.IdTienda}/coupons");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", configuracion.AccessToken);
        solicitud.Headers.UserAgent.ParseAdd(configuracion.UserAgent);

        solicitud.Content = JsonContent.Create(new
        {
            code = codigo,
            type = "absolute",
            value = monto.ToString("0.00", CultureInfo.InvariantCulture),
            max_uses = 1,
            start_date = inicio.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            start_time = inicio.ToString("HH:mm", CultureInfo.InvariantCulture),
            end_date = fin.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            end_time = fin.ToString("HH:mm", CultureInfo.InvariantCulture)
        });

        using HttpResponseMessage respuesta = await cliente.SendAsync(solicitud);
        respuesta.EnsureSuccessStatusCode();

        CuponTiendaNubeResponse? cupon =
            await respuesta.Content.ReadFromJsonAsync<CuponTiendaNubeResponse>();

        if (cupon == null || cupon.id <= 0)
        {
            throw new InvalidOperationException("Tiendanube no devolvió el ID del cupón.");
        }

        return cupon.id;
    }

    public async Task<long?> BuscarCuponPorCodigo(string codigo, int monto)
    {
        TiendaNubeSettings configuracion = _opciones.Value;
        using HttpClient cliente = _clientes.CreateClient("TiendaNube");
        using var solicitud = new HttpRequestMessage(
            HttpMethod.Get, $"{configuracion.IdTienda}/coupons?q={Uri.EscapeDataString(codigo)}");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", configuracion.AccessToken);
        solicitud.Headers.UserAgent.ParseAdd(configuracion.UserAgent);

        using HttpResponseMessage respuesta = await cliente.SendAsync(solicitud);
        respuesta.EnsureSuccessStatusCode();

        var cupones = await respuesta.Content.ReadFromJsonAsync<List<CuponTiendaNubeResponse>>();
        var cupon = cupones?.FirstOrDefault(cupon =>
            cupon.id > 0 &&
            string.Equals(cupon.code, codigo, StringComparison.OrdinalIgnoreCase) &&
            cupon.type == "absolute" &&
            cupon.value == monto &&
            cupon.max_uses == 1 &&
            !cupon.is_deleted);

        return cupon?.id;
    }

    public async Task<bool> CuponSinUso(long idTiendaNube)
    {
        return await ObtenerUsosCupon(idTiendaNube) == 0;
    }

    public async Task<int?> ObtenerUsosCupon(long idTiendaNube)
    {
        using HttpClient cliente = _clientes.CreateClient("TiendaNube");
        using HttpRequestMessage solicitud = CrearSolicitudCupon(HttpMethod.Get, idTiendaNube);
        using HttpResponseMessage respuesta = await cliente.SendAsync(solicitud);
        respuesta.EnsureSuccessStatusCode();

        CuponUsoResponse? cupon = await respuesta.Content.ReadFromJsonAsync<CuponUsoResponse>();
        return cupon?.used;
    }

    public async Task EliminarCupon(long idTiendaNube)
    {
        using HttpClient cliente = _clientes.CreateClient("TiendaNube");
        using HttpRequestMessage solicitud = CrearSolicitudCupon(HttpMethod.Delete, idTiendaNube);
        using HttpResponseMessage respuesta = await cliente.SendAsync(solicitud);
        respuesta.EnsureSuccessStatusCode();
    }

    private HttpRequestMessage CrearSolicitudCupon(HttpMethod metodo, long idTiendaNube)
    {
        TiendaNubeSettings configuracion = _opciones.Value;
        var solicitud = new HttpRequestMessage(
            metodo, $"{configuracion.IdTienda}/coupons/{idTiendaNube}");

        solicitud.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", configuracion.AccessToken);
        solicitud.Headers.UserAgent.ParseAdd(configuracion.UserAgent);
        return solicitud;
    }

    private sealed record CuponUsoResponse(int? used);

    private sealed record CuponTiendaNubeResponse(
        long id,
        string code,
        string type,
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        decimal value,
        int? max_uses,
        bool is_deleted);
}
