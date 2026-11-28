using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class AgendaLembretes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LembretesPausados",
                table: "Usuario",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ChaveCadastro",
                table: "Lembrete",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DataUnica",
                table: "Lembrete",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExcluidoEmUtc",
                table: "Lembrete",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HorariosAdicionais",
                table: "Lembrete",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ProximoEnvioEmUtc",
                table: "Lembrete",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VersaoAgenda",
                table: "Lembrete",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Lembrete_ProximoEnvioEmUtc",
                table: "Lembrete",
                column: "ProximoEnvioEmUtc",
                filter: "[ProximoEnvioEmUtc] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lembrete_UsuarioId_ChaveCadastro",
                table: "Lembrete",
                columns: new[] { "UsuarioId", "ChaveCadastro" },
                unique: true,
                filter: "[ChaveCadastro] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lembrete_ProximoEnvioEmUtc",
                table: "Lembrete");

            migrationBuilder.DropIndex(
                name: "IX_Lembrete_UsuarioId_ChaveCadastro",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "LembretesPausados",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "ChaveCadastro",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "DataUnica",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "ExcluidoEmUtc",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "HorariosAdicionais",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "ProximoEnvioEmUtc",
                table: "Lembrete");

            migrationBuilder.DropColumn(
                name: "VersaoAgenda",
                table: "Lembrete");
        }
    }
}
