using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionTurnos.Infra.Migrations
{
    /// <inheritdoc />
    public partial class Turnos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "turnos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ColaboradorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Inicio = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Fin = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_turnos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_turnos_colaboradores_ColaboradorId",
                        column: x => x.ColaboradorId,
                        principalTable: "colaboradores",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_turnos_ColaboradorId_Inicio",
                table: "turnos",
                columns: new[] { "ColaboradorId", "Inicio" });

            // ADR 000011: dos turnos del mismo colaborador no comparten tiempo, ni con peticiones
            // simultáneas. tsrange incluye el inicio y excluye el fin, como Turno.SeSolapaCon
            migrationBuilder.Sql("""
                ALTER TABLE turnos ADD CONSTRAINT ex_turnos_solape
                EXCLUDE USING gist ("ColaboradorId" WITH =, tsrange("Inicio", "Fin") WITH &&);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "turnos");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");
        }
    }
}
