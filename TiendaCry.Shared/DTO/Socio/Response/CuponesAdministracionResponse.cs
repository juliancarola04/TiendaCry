namespace TiendaCry.Shared.DTO.Socio.Response;

public record SocioConCuponesResponse(int IdSocio, string NumSocio);

public record CuponesAdministracionResponse(
    string NumSocio,
    List<CuponAdministracionResponse> Cupones);

public record CuponAdministracionResponse(
    int Id,
    string? Codigo,
    int Monto,
    DateTime? FechaInicio,
    DateTime FechaFin,
    string Estado,
    bool PuedeCancelar);
