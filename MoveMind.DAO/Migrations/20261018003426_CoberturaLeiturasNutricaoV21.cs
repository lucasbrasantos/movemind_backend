using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class CoberturaLeiturasNutricaoV21 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AlimentoNutriente_AlimentoId_NutrienteId",
                table: "AlimentoNutriente");

            migrationBuilder.DropIndex(
                name: "IX_AlimentoFonte_AlimentoId",
                table: "AlimentoFonte");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_AlimentoId_NutrienteId",
                table: "AlimentoNutriente",
                columns: new[] { "AlimentoId", "NutrienteId" },
                unique: true)
                .Annotation("SqlServer:Include", new[] { "Ativo", "FontePrincipalId", "AlimentoFonteId", "NutrienteFonteId", "QuantidadePor100g", "PossuiTrace" });

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoFonte_AlimentoId",
                table: "AlimentoFonte",
                column: "AlimentoId")
                .Annotation("SqlServer:Include", new[] { "FonteId", "Ativo", "CodigoExterno" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AlimentoNutriente_AlimentoId_NutrienteId",
                table: "AlimentoNutriente");

            migrationBuilder.DropIndex(
                name: "IX_AlimentoFonte_AlimentoId",
                table: "AlimentoFonte");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_AlimentoId_NutrienteId",
                table: "AlimentoNutriente",
                columns: new[] { "AlimentoId", "NutrienteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoFonte_AlimentoId",
                table: "AlimentoFonte",
                column: "AlimentoId");
        }
    }
}
