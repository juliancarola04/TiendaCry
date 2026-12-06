using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TiendaCry.Backend.Migrations;

public partial class _20261206003229_AgregarReservaCupon : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            LOCK TABLE "Cupones" IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "Cupones") THEN
                    RAISE EXCEPTION 'Existen cupones locales. Completá sus códigos reales antes de aplicar esta migración.';
                END IF;
            END;
            $$;
            """);

        migrationBuilder.Sql("""
            DELETE FROM "EstadosCupon" WHERE "Nombre" = 'Vencido';
            """);

        migrationBuilder.AlterColumn<string>(
            name: "IdTiendaNube",
            table: "Cupones",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AlterColumn<DateTime>(
            name: "FechaInicio",
            table: "Cupones",
            type: "timestamp with time zone",
            nullable: true,
            oldClrType: typeof(DateTime),
            oldType: "timestamp with time zone");

        migrationBuilder.AddColumn<string>(
            name: "Codigo",
            table: "Cupones",
            type: "text",
            nullable: false);

        migrationBuilder.CreateIndex(
            name: "IX_Cupones_Codigo",
            table: "Cupones",
            column: "Codigo",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            LOCK TABLE "Cupones" IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "Cupones") THEN
                    RAISE EXCEPTION 'Existen cupones locales. Revertir esta migración eliminaría sus códigos.';
                END IF;
            END;
            $$;
            """);

        migrationBuilder.Sql("""
            DELETE FROM "EstadosCupon" WHERE "Nombre" = 'PendienteEmision';
            INSERT INTO "EstadosCupon" ("Nombre")
            SELECT 'Vencido'
            WHERE NOT EXISTS (SELECT 1 FROM "EstadosCupon" WHERE "Nombre" = 'Vencido');
            """);

        migrationBuilder.DropIndex(
            name: "IX_Cupones_Codigo",
            table: "Cupones");

        migrationBuilder.DropColumn(
            name: "Codigo",
            table: "Cupones");

        migrationBuilder.AlterColumn<string>(
            name: "IdTiendaNube",
            table: "Cupones",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AlterColumn<DateTime>(
            name: "FechaInicio",
            table: "Cupones",
            type: "timestamp with time zone",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "timestamp with time zone",
            oldNullable: true);
    }
}
