namespace TiendaCry.Backend.Options;

public class MercadoPagoSettings
{
    public string AccessToken { get; set; } = string.Empty;
    public decimal PrecioMembresia { get; set; }
    public string WebhookSecret { get; set; } = string.Empty;
    public int? MontoMensualCupones { get; set; }
}
