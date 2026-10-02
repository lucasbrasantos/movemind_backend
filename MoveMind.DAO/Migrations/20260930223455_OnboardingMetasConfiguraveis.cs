using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class OnboardingMetasConfiguraveis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MetaHabito_UsuarioId_TipoHabito",
                table: "MetaHabito");

            migrationBuilder.AddColumn<string>(
                name: "PreferenciasUso",
                table: "PerfilSaude",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PrioridadeHabito",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TipoHabito = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrioridadeHabito", x => x.Id);
                    table.CheckConstraint("CK_PrioridadeHabito_TipoHabito", "[TipoHabito] IN (1,2)");
                    table.ForeignKey(
                        name: "FK_PrioridadeHabito_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MetaHabito_UsuarioId_TipoHabito_DataInicioVigencia",
                table: "MetaHabito",
                columns: new[] { "UsuarioId", "TipoHabito", "DataInicioVigencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrioridadeHabito_UsuarioId_TipoHabito",
                table: "PrioridadeHabito",
                columns: new[] { "UsuarioId", "TipoHabito" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrioridadeHabito");

            migrationBuilder.DropIndex(
                name: "IX_MetaHabito_UsuarioId_TipoHabito_DataInicioVigencia",
                table: "MetaHabito");

            migrationBuilder.DropColumn(
                name: "PreferenciasUso",
                table: "PerfilSaude");

            migrationBuilder.CreateIndex(
                name: "IX_MetaHabito_UsuarioId_TipoHabito",
                table: "MetaHabito",
                columns: new[] { "UsuarioId", "TipoHabito" },
                unique: true,
                filter: "[Ativa] = 1");
        }
    }
}
