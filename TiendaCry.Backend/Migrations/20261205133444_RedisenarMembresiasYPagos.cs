using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TiendaCry.Backend.Migrations;

/// <inheritdoc />
public partial class _20261205133444_RedisenarMembresiasYPagos : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        VerificarQueNoHayaRegistros(migrationBuilder);

        migrationBuilder.DropForeignKey(
            name: "FK_Membresias_EstadosMembresia_IdEstadoMembresia",
            table: "Membresias");

        migrationBuilder.DropForeignKey(
            name: "FK_PagosMembresiaMercadoPago_Membresias_IdMembresia",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropTable(
            name: "EstadosMembresia");

        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_IdMembresia",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropIndex(
            name: "IX_Membresias_IdEstadoMembresia",
            table: "Membresias");

        migrationBuilder.DropColumn(
            name: "IdPreferenciaMP",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropColumn(
            name: "Moneda",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropColumn(
            name: "IdEstadoMembresia",
            table: "Membresias");

        migrationBuilder.AlterColumn<decimal>(
            name: "Monto",
            table: "PagosMembresiaMercadoPago",
            type: "numeric(12,2)",
            precision: 12,
            scale: 2,
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AlterColumn<int>(
            name: "IdMembresia",
            table: "PagosMembresiaMercadoPago",
            type: "integer",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddColumn<string>(
            name: "CheckoutUrl",
            table: "PagosMembresiaMercadoPago",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IdOrdenMP",
            table: "PagosMembresiaMercadoPago",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "IdSocio",
            table: "PagosMembresiaMercadoPago",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<DateTime>(
            name: "FechaCancelacion",
            table: "Membresias",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddUniqueConstraint(
            name: "AK_Membresias_Id_IdSocio",
            table: "Membresias",
            columns: new[] { "Id", "IdSocio" });

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_ExternalReferenceMP",
            table: "PagosMembresiaMercadoPago",
            column: "ExternalReferenceMP",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_IdMembresia_IdSocio",
            table: "PagosMembresiaMercadoPago",
            columns: new[] { "IdMembresia", "IdSocio" });

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_IdOrdenMP",
            table: "PagosMembresiaMercadoPago",
            column: "IdOrdenMP",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_IdSocio",
            table: "PagosMembresiaMercadoPago",
            column: "IdSocio");

        migrationBuilder.AddCheckConstraint(
            name: "CK_PagosMembresiaMercadoPago_MontoPositivo",
            table: "PagosMembresiaMercadoPago",
            sql: "\"Monto\" > 0");

        migrationBuilder.AddForeignKey(
            name: "FK_PagosMembresiaMercadoPago_Membresias_IdMembresia_IdSocio",
            table: "PagosMembresiaMercadoPago",
            columns: new[] { "IdMembresia", "IdSocio" },
            principalTable: "Membresias",
            principalColumns: new[] { "Id", "IdSocio" },
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PagosMembresiaMercadoPago_Socios_IdSocio",
            table: "PagosMembresiaMercadoPago",
            column: "IdSocio",
            principalTable: "Socios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        VerificarQueNoHayaRegistros(migrationBuilder);

        migrationBuilder.DropForeignKey(
            name: "FK_PagosMembresiaMercadoPago_Membresias_IdMembresia_IdSocio",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropForeignKey(
            name: "FK_PagosMembresiaMercadoPago_Socios_IdSocio",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_ExternalReferenceMP",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_IdMembresia_IdSocio",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_IdOrdenMP",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_IdSocio",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropCheckConstraint(
            name: "CK_PagosMembresiaMercadoPago_MontoPositivo",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropUniqueConstraint(
            name: "AK_Membresias_Id_IdSocio",
            table: "Membresias");

        migrationBuilder.DropColumn(
            name: "CheckoutUrl",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropColumn(
            name: "IdOrdenMP",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropColumn(
            name: "IdSocio",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropColumn(
            name: "FechaCancelacion",
            table: "Membresias");

        migrationBuilder.AlterColumn<int>(
            name: "Monto",
            table: "PagosMembresiaMercadoPago",
            type: "integer",
            nullable: false,
            oldClrType: typeof(decimal),
            oldType: "numeric(12,2)",
            oldPrecision: 12,
            oldScale: 2);

        migrationBuilder.AlterColumn<int>(
            name: "IdMembresia",
            table: "PagosMembresiaMercadoPago",
            type: "integer",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "integer",
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "IdPreferenciaMP",
            table: "PagosMembresiaMercadoPago",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Moneda",
            table: "PagosMembresiaMercadoPago",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<int>(
            name: "IdEstadoMembresia",
            table: "Membresias",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "EstadosMembresia",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Nombre = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EstadosMembresia", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_IdMembresia",
            table: "PagosMembresiaMercadoPago",
            column: "IdMembresia");

        migrationBuilder.CreateIndex(
            name: "IX_Membresias_IdEstadoMembresia",
            table: "Membresias",
            column: "IdEstadoMembresia");

        migrationBuilder.AddForeignKey(
            name: "FK_Membresias_EstadosMembresia_IdEstadoMembresia",
            table: "Membresias",
            column: "IdEstadoMembresia",
            principalTable: "EstadosMembresia",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_PagosMembresiaMercadoPago_Membresias_IdMembresia",
            table: "PagosMembresiaMercadoPago",
            column: "IdMembresia",
            principalTable: "Membresias",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    private static void VerificarQueNoHayaRegistros(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            LOCK TABLE "Membresias", "PagosMembresiaMercadoPago" IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "Membresias")
                    OR EXISTS (SELECT 1 FROM "PagosMembresiaMercadoPago") THEN
                    RAISE EXCEPTION 'Existen membresías o pagos. Este cambio de esquema requiere migrar sus datos explícitamente.';
                END IF;
            END;
            $$;
            """);
    }
}
