using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class InstalacoesPush : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstalacaoPush",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Fid = table.Column<string>(type: "varchar(128)", unicode: false, maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Ativa = table.Column<bool>(type: "bit", nullable: false),
                    AtualizadaEmUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Versao = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstalacaoPush", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstalacaoPush_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstalacaoPush_Fid",
                table: "InstalacaoPush",
                column: "Fid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstalacaoPush_UsuarioId_Ativa_AtualizadaEmUtc",
                table: "InstalacaoPush",
                columns: new[] { "UsuarioId", "Ativa", "AtualizadaEmUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstalacaoPush");
        }
    }
}
