namespace TiendaCry.Backend.Models
{
    public class PagoMembresiaMercadoPago
    {
        public int Id { get; set; }
        public decimal Monto { get; set; }
        public DateTime? FechaPago { get; set; }
        public string? IdPagoMP { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaCierre { get; set; }
        public string? IdOrdenMP { get; set; }
        public string? CheckoutUrl { get; set; }
        public required string ExternalReferenceMP { get; set; }
        public int IdEstadoPagoMembresia { get; set; }
        public int IdSocio { get; set; }
        public int? IdMembresia { get; set; }

        public EstadoPagoMembresia EstadoPagoMembresia { get; set; } = null!;
        public Socio Socio { get; set; } = null!;
        public Membresia? Membresia { get; set; }
    }
}
