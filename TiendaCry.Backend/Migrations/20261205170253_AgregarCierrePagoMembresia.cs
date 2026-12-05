using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiendaCry.Backend.Migrations;

public partial class _20261205170253_AgregarCierrePagoMembresia : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_IdSocio",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.AddColumn<DateTime>(
            name: "FechaCierre",
            table: "PagosMembresiaMercadoPago",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_SocioAbierto",
            table: "PagosMembresiaMercadoPago",
            column: "IdSocio",
            unique: true,
            filter: "\"FechaCierre\" IS NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_PagosMembresiaMercadoPago_SocioAbierto",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.DropColumn(
            name: "FechaCierre",
            table: "PagosMembresiaMercadoPago");

        migrationBuilder.CreateIndex(
            name: "IX_PagosMembresiaMercadoPago_IdSocio",
            table: "PagosMembresiaMercadoPago",
            column: "IdSocio");
    }
}
