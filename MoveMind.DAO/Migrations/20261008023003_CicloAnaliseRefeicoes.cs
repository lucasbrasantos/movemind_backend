using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class CicloAnaliseRefeicoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AnaliseImagemRefeicao_RegistroRefeicao_RegistroRefeicaoId",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropForeignKey(
                name: "FK_RegistroRefeicaoItemNutriente_Nutriente_NutrienteId",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_NutrienteId",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItemNutriente_Quantidade",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_NivelConfianca",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantidade",
                table: "RegistroRefeicaoItemNutriente",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,3)",
                oldPrecision: 10,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<decimal>(
                name: "BaseQuantidade",
                table: "RegistroRefeicaoItemNutriente",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "BaseUnidade",
                table: "RegistroRefeicaoItemNutriente",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Codigo",
                table: "RegistroRefeicaoItemNutriente",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FonteDados",
                table: "RegistroRefeicaoItemNutriente",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Nome",
                table: "RegistroRefeicaoItemNutriente",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "PossuiTrace",
                table: "RegistroRefeicaoItemNutriente",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "QuantidadePor100g",
                table: "RegistroRefeicaoItemNutriente",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Sodio",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantidade",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,3)",
                oldPrecision: 10,
                oldScale: 3);

            migrationBuilder.AlterColumn<decimal>(
                name: "Proteinas",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Gorduras",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Fibras",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Carboidratos",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Calorias",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Acucares",
                table: "RegistroRefeicaoItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaseNutricionalJson",
                table: "RegistroRefeicaoItem",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExcluidoEmUtc",
                table: "RegistroRefeicao",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FotoObjeto",
                table: "RegistroRefeicao",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HashConteudo",
                table: "RegistroRefeicao",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdRequisicao",
                table: "RegistroRefeicao",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Versao",
                table: "RegistroRefeicao",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<int>(
                name: "RegistroRefeicaoId",
                table: "AnaliseImagemRefeicao",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<float>(
                name: "NivelConfianca",
                table: "AnaliseImagemRefeicao",
                type: "real",
                nullable: true,
                oldClrType: typeof(float),
                oldType: "real");

            migrationBuilder.AddColumn<string>(
                name: "CodigoFalha",
                table: "AnaliseImagemRefeicao",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CriadaEmUtc",
                table: "AnaliseImagemRefeicao",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "Estado",
                table: "AnaliseImagemRefeicao",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "ExclusaoFotoPendente",
                table: "AnaliseImagemRefeicao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiraEmUtc",
                table: "AnaliseImagemRefeicao",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FalhaRecuperavel",
                table: "AnaliseImagemRefeicao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "FinalizadaEmUtc",
                table: "AnaliseImagemRefeicao",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HashConteudo",
                table: "AnaliseImagemRefeicao",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdRequisicao",
                table: "AnaliseImagemRefeicao",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagemContentType",
                table: "AnaliseImagemRefeicao",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ImagemDisponivel",
                table: "AnaliseImagemRefeicao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ImagemObjeto",
                table: "AnaliseImagemRefeicao",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "IniciadaEmUtc",
                table: "AnaliseImagemRefeicao",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProximaLimpezaEmUtc",
                table: "AnaliseImagemRefeicao",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReprocessamentosJson",
                table: "AnaliseImagemRefeicao",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<int>(
                name: "Tentativas",
                table: "AnaliseImagemRefeicao",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "UsuarioId",
                table: "AnaliseImagemRefeicao",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "Versao",
                table: "AnaliseImagemRefeicao",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Preenche os registros legados antes dos novos indices, checks e FKs.
            // Os nutrientes historicos nao sao recalculados a partir do catalogo atual.
            migrationBuilder.Sql("""
                UPDATE a SET UsuarioId = r.UsuarioId, Estado = 5,
                    CriadaEmUtc = a.DataAnalise, IniciadaEmUtc = a.DataAnalise,
                    FinalizadaEmUtc = a.DataAnalise, Versao = NEWID()
                FROM dbo.AnaliseImagemRefeicao a
                INNER JOIN dbo.RegistroRefeicao r ON r.Id = a.RegistroRefeicaoId;

                IF EXISTS (SELECT 1 FROM dbo.AnaliseImagemRefeicao WHERE UsuarioId = 0)
                    THROW 51000, 'Analise legada sem proprietario. Corrija antes de aplicar a migration.', 1;

                UPDATE dbo.RegistroRefeicao SET Versao = NEWID();

                UPDATE sn SET Codigo = n.Codigo, Nome = n.Nome, FonteDados = i.FonteDados,
                    BaseQuantidade = CASE WHEN i.Unidade = 'g' THEN 100 ELSE 1 END,
                    BaseUnidade = i.Unidade,
                    QuantidadePor100g = CASE WHEN i.Unidade = 'g' AND i.Quantidade > 0
                        THEN CAST(sn.Quantidade * 100 / i.Quantidade AS decimal(18,6)) ELSE NULL END
                FROM dbo.RegistroRefeicaoItemNutriente sn
                INNER JOIN dbo.Nutriente n ON n.Id = sn.NutrienteId
                INNER JOIN dbo.RegistroRefeicaoItem i ON i.Id = sn.RegistroRefeicaoItemId;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_Codigo",
                table: "RegistroRefeicaoItemNutriente",
                columns: new[] { "RegistroRefeicaoItemId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                columns: new[] { "RegistroRefeicaoItemId", "NutrienteId" },
                unique: true,
                filter: "[NutrienteId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItemNutriente_Base",
                table: "RegistroRefeicaoItemNutriente",
                sql: "[BaseQuantidade] > 0 AND ([QuantidadePor100g] IS NULL OR [QuantidadePor100g] >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItemNutriente_Quantidade",
                table: "RegistroRefeicaoItemNutriente",
                sql: "[Quantidade] IS NULL OR [Quantidade] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItem_BaseNutricionalJson",
                table: "RegistroRefeicaoItem",
                sql: "[BaseNutricionalJson] IS NULL OR ISJSON([BaseNutricionalJson]) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicao_UsuarioId_IdRequisicao",
                table: "RegistroRefeicao",
                columns: new[] { "UsuarioId", "IdRequisicao" },
                unique: true,
                filter: "[IdRequisicao] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AnaliseImagemRefeicao_Estado_CriadaEmUtc",
                table: "AnaliseImagemRefeicao",
                columns: new[] { "Estado", "CriadaEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AnaliseImagemRefeicao_ExclusaoFotoPendente_ProximaLimpezaEmUtc",
                table: "AnaliseImagemRefeicao",
                columns: new[] { "ExclusaoFotoPendente", "ProximaLimpezaEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AnaliseImagemRefeicao_UsuarioId_IdRequisicao",
                table: "AnaliseImagemRefeicao",
                columns: new[] { "UsuarioId", "IdRequisicao" },
                unique: true,
                filter: "[IdRequisicao] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_Confirmada",
                table: "AnaliseImagemRefeicao",
                sql: "[Estado] <> 5 OR [RegistroRefeicaoId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_Estado",
                table: "AnaliseImagemRefeicao",
                sql: "[Estado] IN (1,2,3,4,5,6,7,8)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_NivelConfianca",
                table: "AnaliseImagemRefeicao",
                sql: "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_ReprocessamentosJson",
                table: "AnaliseImagemRefeicao",
                sql: "ISJSON([ReprocessamentosJson]) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_Tentativas",
                table: "AnaliseImagemRefeicao",
                sql: "[Tentativas] >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_AnaliseImagemRefeicao_RegistroRefeicao_RegistroRefeicaoId",
                table: "AnaliseImagemRefeicao",
                column: "RegistroRefeicaoId",
                principalTable: "RegistroRefeicao",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_AnaliseImagemRefeicao_Usuario_UsuarioId",
                table: "AnaliseImagemRefeicao",
                column: "UsuarioId",
                principalTable: "Usuario",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_RegistroRefeicaoItemNutriente_Nutriente_NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                column: "NutrienteId",
                principalTable: "Nutriente",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // O schema anterior nao consegue representar rascunhos, tracos ou nutrientes manuais.
            // Bloqueia downgrade que perderia dados, em vez de substituir desconhecidos por zero.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.AnaliseImagemRefeicao WHERE RegistroRefeicaoId IS NULL OR IdRequisicao IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM dbo.RegistroRefeicao WHERE IdRequisicao IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM dbo.RegistroRefeicaoItemNutriente WHERE NutrienteId IS NULL OR Quantidade IS NULL OR PossuiTrace = 1)
                    THROW 51001, 'Downgrade requer tratamento explicito dos registros do novo fluxo de alimentacao.', 1;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_AnaliseImagemRefeicao_RegistroRefeicao_RegistroRefeicaoId",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropForeignKey(
                name: "FK_AnaliseImagemRefeicao_Usuario_UsuarioId",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropForeignKey(
                name: "FK_RegistroRefeicaoItemNutriente_Nutriente_NutrienteId",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_Codigo",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_NutrienteId",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItemNutriente_Base",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItemNutriente_Quantidade",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RegistroRefeicaoItem_BaseNutricionalJson",
                table: "RegistroRefeicaoItem");

            migrationBuilder.DropIndex(
                name: "IX_RegistroRefeicao_UsuarioId_IdRequisicao",
                table: "RegistroRefeicao");

            migrationBuilder.DropIndex(
                name: "IX_AnaliseImagemRefeicao_Estado_CriadaEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropIndex(
                name: "IX_AnaliseImagemRefeicao_ExclusaoFotoPendente_ProximaLimpezaEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropIndex(
                name: "IX_AnaliseImagemRefeicao_UsuarioId_IdRequisicao",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_Confirmada",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_Estado",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_NivelConfianca",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_ReprocessamentosJson",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_Tentativas",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "BaseQuantidade",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "BaseUnidade",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "Codigo",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "FonteDados",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "Nome",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "PossuiTrace",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "QuantidadePor100g",
                table: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropColumn(
                name: "BaseNutricionalJson",
                table: "RegistroRefeicaoItem");

            migrationBuilder.DropColumn(
                name: "ExcluidoEmUtc",
                table: "RegistroRefeicao");

            migrationBuilder.DropColumn(
                name: "FotoObjeto",
                table: "RegistroRefeicao");

            migrationBuilder.DropColumn(
                name: "HashConteudo",
                table: "RegistroRefeicao");

            migrationBuilder.DropColumn(
                name: "IdRequisicao",
                table: "RegistroRefeicao");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "RegistroRefeicao");

            migrationBuilder.DropColumn(
                name: "CodigoFalha",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "CriadaEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ExclusaoFotoPendente",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ExpiraEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "FalhaRecuperavel",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "FinalizadaEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "HashConteudo",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "IdRequisicao",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ImagemContentType",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ImagemDisponivel",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ImagemObjeto",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "IniciadaEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ProximaLimpezaEmUtc",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "ReprocessamentosJson",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "Tentativas",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "UsuarioId",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "AnaliseImagemRefeicao");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantidade",
                table: "RegistroRefeicaoItemNutriente",
                type: "decimal(10,3)",
                precision: 10,
                scale: 3,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Sodio",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantidade",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,3)",
                precision: 10,
                scale: 3,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<decimal>(
                name: "Proteinas",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Gorduras",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Fibras",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Carboidratos",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Calorias",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Acucares",
                table: "RegistroRefeicaoItem",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "RegistroRefeicaoId",
                table: "AnaliseImagemRefeicao",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<float>(
                name: "NivelConfianca",
                table: "AnaliseImagemRefeicao",
                type: "real",
                nullable: false,
                defaultValue: 0f,
                oldClrType: typeof(float),
                oldType: "real",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                columns: new[] { "RegistroRefeicaoItemId", "NutrienteId" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RegistroRefeicaoItemNutriente_Quantidade",
                table: "RegistroRefeicaoItemNutriente",
                sql: "[Quantidade] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnaliseImagemRefeicao_NivelConfianca",
                table: "AnaliseImagemRefeicao",
                sql: "[NivelConfianca] >= 0 AND [NivelConfianca] <= 1");

            migrationBuilder.AddForeignKey(
                name: "FK_AnaliseImagemRefeicao_RegistroRefeicao_RegistroRefeicaoId",
                table: "AnaliseImagemRefeicao",
                column: "RegistroRefeicaoId",
                principalTable: "RegistroRefeicao",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RegistroRefeicaoItemNutriente_Nutriente_NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                column: "NutrienteId",
                principalTable: "Nutriente",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
