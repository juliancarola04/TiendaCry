namespace TiendaCry.Shared.DTO.Socio.Response;

public record EstadoMembresiaSocioResponse(
    DateTime? FechaFin,
    int? MontoMensualCupones,
    bool PagoEnConfirmacion);
