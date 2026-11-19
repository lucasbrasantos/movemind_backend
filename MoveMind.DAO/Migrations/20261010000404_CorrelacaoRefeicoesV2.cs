using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class CorrelacaoRefeicoesV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItem_FonteDados",
                table: "RegistroRefeicaoItem");

            migrationBuilder.AddColumn<string>(
                name: "ProvenienciaJson",
                table: "RegistroRefeicaoItem",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EtapaProcessamento",
                table: "AnaliseImagemRefeicao",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessamentoExpiraEmUtc",
                table: "AnaliseImagemRefeicao",
                type: "datetime2(0)",
                precision: 0,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VersaoFluxo",
                table: "AnaliseImagemRefeicao",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItem_FonteDados",
                table: "RegistroRefeicaoItem",
                sql: "[FonteDados] IN ('Manual','TBCA','OpenFoodFacts','IA','IAEstimada')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItem_ProvenienciaJson",
                table: "RegistroRefeicaoItem",
                sql: "[ProvenienciaJson] IS NULL OR ISJSON([ProvenienciaJson]) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_VersaoFluxo",
                table: "AnaliseImagemRefeicao",
                sql: "[VersaoFluxo] IN (1,2)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItem_FonteDados",
                table: "RegistroRefeicaoItem");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItem_ProvenienciaJson",
                table: "RegistroRefeicaoItem");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_VersaoFluxo",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ProvenienciaJson",
                table: "RegistroRefeicaoItem");

            migrationBuilder.DropColumn(
                name: "EtapaProcessamento",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ProcessamentoExpiraEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "VersaoFluxo",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItem_FonteDados",
                table: "RegistroRefeicaoItem",
                sql: "[FonteDados] IN ('Manual','TBCA','OpenFoodFacts','IA')");
        }
    }
}
