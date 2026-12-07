using System.Net;
using System.Net.Http.Json;
using TiendaCry.Shared.DTO.Socio.Response;

namespace TiendaCry.Web.Services;

public class CuponService
{
    private const string RutaSocios = "api/administracion/cupones/socios";
    private readonly AutenticacionService _autenticacionService;

    public CuponService(AutenticacionService autenticacionService)
    {
        _autenticacionService = autenticacionService;
    }

    public Task<List<SocioConCuponesResponse>> ListarSocios()
    {
        return Obtener<List<SocioConCuponesResponse>>(
            RutaSocios, "No se pudieron cargar los socios.");
    }

    public Task<CuponesAdministracionResponse> ObtenerHistorial(int idSocio)
    {
        return Obtener<CuponesAdministracionResponse>(
            $"{RutaSocios}/{idSocio}", "No se pudo cargar el historial de cupones.");
    }

    public async Task Cancelar(int idSocio, int idCupon)
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Delete, $"{RutaSocios}/{idSocio}/{idCupon}"));

        if (respuesta.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.ServiceUnavailable)
        {
            string mensaje = await respuesta.Content.ReadAsStringAsync();
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(mensaje)
                ? "No se pudo cancelar el cupón."
                : mensaje);
        }

        respuesta.EnsureSuccessStatusCode();
    }

    private async Task<T> Obtener<T>(string ruta, string mensaje) where T : class
    {
        using HttpResponseMessage respuesta = await _autenticacionService.EnviarAutenticado(
            () => new HttpRequestMessage(HttpMethod.Get, ruta));

        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException(mensaje);
    }
}
