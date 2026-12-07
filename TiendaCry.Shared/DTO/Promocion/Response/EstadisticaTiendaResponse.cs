namespace TiendaCry.Shared.DTO.Promocion.Response;

public record EstadisticaTiendaResponse(
    string NombreTienda,
    int PromocionesHistoricas,
    int CanjesTotales);
