using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiendaCry.Backend.Models;

namespace TiendaCry.Backend.Data.Configuraciones
{
    public class PagoMembresiaMercadoPagoConfiguracion : IEntityTypeConfiguration<PagoMembresiaMercadoPago>
    {
        public void Configure(EntityTypeBuilder<PagoMembresiaMercadoPago> builder)
        {
            builder.ToTable("PagosMembresiaMercadoPago", tabla =>
                tabla.HasCheckConstraint("CK_PagosMembresiaMercadoPago_MontoPositivo", "\"Monto\" > 0"));

            builder.HasKey(p => p.Id);

            builder.Property(p => p.FechaPago)
                .IsConcurrencyToken()
                .IsRequired(false)
                .HasColumnType("timestamp with time zone");

            builder.Property(p => p.IdPagoMP)
                .IsRequired(false);

            builder.Property(p => p.Monto)
                .HasPrecision(12, 2);

            builder.Property(p => p.FechaCreacion)
                .IsRequired()
                .HasColumnType("timestamp with time zone");

            builder.Property(p => p.ExternalReferenceMP)
                .IsRequired();

            builder.HasOne(p => p.EstadoPagoMembresia)
                .WithMany(e => e.PagosMembresiaMercadoPago)
                .HasForeignKey(p => p.IdEstadoPagoMembresia)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Socio)
                .WithMany()
                .HasForeignKey(p => p.IdSocio)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(p => p.Membresia)
                .WithMany(m => m.PagosMembresiaMercadoPago)
                .HasForeignKey(p => new { p.IdMembresia, p.IdSocio })
                .HasPrincipalKey(m => new { m.Id, m.IdSocio })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(p => p.ExternalReferenceMP).IsUnique();
            builder.HasIndex(p => p.IdOrdenMP).IsUnique();

            builder.Property(p => p.FechaCierre)
                .HasColumnType("timestamp with time zone");

            builder.HasIndex(p => p.IdSocio, "IX_PagosMembresiaMercadoPago_SocioAbierto")
                .IsUnique()
                .HasFilter("\"FechaCierre\" IS NULL");

            builder.HasIndex(p => p.IdPagoMP)
                .IsUnique()
                .HasFilter("\"IdPagoMP\" IS NOT NULL");
        }
    }
}
