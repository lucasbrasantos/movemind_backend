using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class CentralNotificacoesPush : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArquivadaEm",
                table: "Notificacao",
                type: "datetime2(0)",
                precision: 0,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoPush",
                table: "Notificacao",
                type: "varchar(32)",
                unicode: false,
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notificacao_UsuarioId_Canal_ArquivadaEm_Id",
                table: "Notificacao",
                columns: new[] { "UsuarioId", "Canal", "ArquivadaEm", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notificacao_UsuarioId_Canal_ArquivadaEm_Id",
                table: "Notificacao");

            migrationBuilder.DropColumn(
                name: "ArquivadaEm",
                table: "Notificacao");

            migrationBuilder.DropColumn(
                name: "TipoPush",
                table: "Notificacao");
        }
    }
}
