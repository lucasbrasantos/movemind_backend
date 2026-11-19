using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class MetasAlimentaresDiarias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracaoMetaAlimentacao",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Versao = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracaoMetaAlimentacao", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_ConfiguracaoMetaAlimentacao_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MetaAlimentacao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Fim = table.Column<DateOnly>(type: "date", nullable: true),
                    CaloriasKcal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ProteinasG = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CarboidratosDisponiveisG = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    GordurasG = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetaAlimentacao", x => x.Id);
                    table.CheckConstraint("CK_MetaAlimentacao_CaloriasKcal", "[CaloriasKcal] IS NULL OR [CaloriasKcal] > 0");
                    table.CheckConstraint("CK_MetaAlimentacao_CarboidratosDisponiveisG", "[CarboidratosDisponiveisG] IS NULL OR [CarboidratosDisponiveisG] > 0");
                    table.CheckConstraint("CK_MetaAlimentacao_GordurasG", "[GordurasG] IS NULL OR [GordurasG] > 0");
                    table.CheckConstraint("CK_MetaAlimentacao_ProteinasG", "[ProteinasG] IS NULL OR [ProteinasG] > 0");
                    table.CheckConstraint("CK_MetaAlimentacao_Vigencia", "[Fim] IS NULL OR [Fim] >= [Inicio]");
                    table.ForeignKey(
                        name: "FK_MetaAlimentacao_ConfiguracaoMetaAlimentacao_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "ConfiguracaoMetaAlimentacao",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MetaAlimentacao_UsuarioId_Inicio",
                table: "MetaAlimentacao",
                columns: new[] { "UsuarioId", "Inicio" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MetaAlimentacao");

            migrationBuilder.DropTable(
                name: "ConfiguracaoMetaAlimentacao");
        }
    }
}
