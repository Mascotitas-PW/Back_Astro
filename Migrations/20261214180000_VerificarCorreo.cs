using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace back.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261214180000_VerificarCorreo")]
public partial class VerificarCorreo : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "CodigoVerificacionEnviadoUtc",
            table: "Usuarios",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "CodigoVerificacionExpiraUtc",
            table: "Usuarios",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CodigoVerificacionHash",
            table: "Usuarios",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "EmailVerificado",
            table: "Usuarios",
            type: "boolean",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<int>(
            name: "IntentosCodigoVerificacion",
            table: "Usuarios",
            type: "integer",
            nullable: false,
            defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CodigoVerificacionEnviadoUtc", table: "Usuarios");
        migrationBuilder.DropColumn(name: "CodigoVerificacionExpiraUtc", table: "Usuarios");
        migrationBuilder.DropColumn(name: "CodigoVerificacionHash", table: "Usuarios");
        migrationBuilder.DropColumn(name: "EmailVerificado", table: "Usuarios");
        migrationBuilder.DropColumn(name: "IntentosCodigoVerificacion", table: "Usuarios");
    }
}
