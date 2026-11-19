using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class PrioridadeAlimentacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PrioridadeHabito_TipoHabito",
                table: "PrioridadeHabito");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PrioridadeHabito_TipoHabito",
                table: "PrioridadeHabito",
                sql: "[TipoHabito] IN (1,2,3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PrioridadeHabito_TipoHabito",
                table: "PrioridadeHabito");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PrioridadeHabito_TipoHabito",
                table: "PrioridadeHabito",
                sql: "[TipoHabito] IN (1,2)");
        }
    }
}
