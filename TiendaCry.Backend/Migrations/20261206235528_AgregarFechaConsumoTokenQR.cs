using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiendaCry.Backend.Migrations;

/// <inheritdoc />
public partial class _20261206235528_AgregarFechaConsumoTokenQR : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "FechaConsumo",
            table: "TokensQR",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FechaConsumo",
            table: "TokensQR");
    }
}
