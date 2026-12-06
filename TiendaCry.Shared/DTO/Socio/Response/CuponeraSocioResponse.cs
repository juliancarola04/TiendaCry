namespace TiendaCry.Shared.DTO.Socio.Response;

public record CuponeraSocioResponse(
    decimal SaldoDisponible,
    IReadOnlyList<CuponSocioResponse> Cupones);

public record CuponSocioResponse(
    int Id,
    string? Codigo,
    int Monto,
    string Estado,
    bool PuedeCancelar);
