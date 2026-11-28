using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class MedicamentosNaAgenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MedicamentoId",
                table: "Lembrete",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lembrete_MedicamentoId",
                table: "Lembrete",
                column: "MedicamentoId",
                unique: true,
                filter: "[MedicamentoId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Lembrete_Medicamento_MedicamentoId",
                table: "Lembrete",
                column: "MedicamentoId",
                principalTable: "Medicamento",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lembrete_Medicamento_MedicamentoId",
                table: "Lembrete");

            migrationBuilder.DropIndex(
                name: "IX_Lembrete_MedicamentoId",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "MedicamentoId",
                table: "Lembrete");
        }
    }
}
