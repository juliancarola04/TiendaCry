namespace TiendaCry.Shared.DTO.Socio.Response;

public record GenerarCuponResponse(
    int Id,
    string Estado,
    string? Codigo,
    int Monto,
    DateTime? FechaInicio,
    DateTime FechaFin);
