using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class BuscaNutricionalV21 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VersaoIndiceBusca",
                table: "Alimento",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AlimentoTermoBusca",
                columns: table => new
                {
                    AlimentoId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    Termo = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlimentoTermoBusca", x => new { x.AlimentoId, x.Tipo, x.Termo });
                    table.CheckConstraint("CK_AlimentoTermoBusca_Tipo", "[Tipo] IN (1,2,3)");
                    table.ForeignKey(
                        name: "FK_AlimentoTermoBusca_Alimento_AlimentoId",
                        column: x => x.AlimentoId,
                        principalTable: "Alimento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alimento_VersaoIndiceBusca_Id",
                table: "Alimento",
                columns: new[] { "VersaoIndiceBusca", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoTermoBusca_Termo_Tipo_AlimentoId",
                table: "AlimentoTermoBusca",
                columns: new[] { "Termo", "Tipo", "AlimentoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlimentoTermoBusca");

            migrationBuilder.DropIndex(
                name: "IX_Alimento_VersaoIndiceBusca_Id",
                table: "Alimento");

            migrationBuilder.DropColumn(
                name: "VersaoIndiceBusca",
                table: "Alimento");
        }
    }
}
