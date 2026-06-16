using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveMind.DAO.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Alimento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Categoria = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Marca = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CodigoBarras = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CriadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alimento", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Fonte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UrlBase = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CriadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fonte", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Nutriente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    UnidadePadrao = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Grupo = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CriadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Nutriente", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AspNetUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    NomeCompleto = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    NomeSocial = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DataNascimento = table.Column<DateTime>(type: "date", nullable: true),
                    FotoUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UltimoAcessoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuario_AspNetUsers_AspNetUserId",
                        column: x => x.AspNetUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CacheNutricional",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChaveBusca = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    FonteId = table.Column<int>(type: "int", nullable: false),
                    CodigoOrigem = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    UrlOrigem = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    AlimentoId = table.Column<int>(type: "int", nullable: true),
                    ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PayloadBruto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DataConsulta = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DataExpiracao = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    NivelConfianca = table.Column<float>(type: "real", nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CacheNutricional", x => x.Id);
                    table.CheckConstraint("CK_CacheNutricional_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                    table.CheckConstraint("CK_CacheNutricional_PayloadBruto", "[PayloadBruto] IS NULL OR ISJSON([PayloadBruto]) = 1");
                    table.CheckConstraint("CK_CacheNutricional_ResultadoJson", "ISJSON([ResultadoJson]) = 1");
                    table.ForeignKey(
                        name: "FK_CacheNutricional_Alimento_AlimentoId",
                        column: x => x.AlimentoId,
                        principalTable: "Alimento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CacheNutricional_Fonte_FonteId",
                        column: x => x.FonteId,
                        principalTable: "Fonte",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ImportacaoLote",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FonteId = table.Column<int>(type: "int", nullable: false),
                    ImportadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ArquivoNome = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ArquivoHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FormatoArquivo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    TotalRegistros = table.Column<int>(type: "int", nullable: false),
                    RegistrosCriados = table.Column<int>(type: "int", nullable: false),
                    RegistrosAtualizados = table.Column<int>(type: "int", nullable: false),
                    RegistrosIgnorados = table.Column<int>(type: "int", nullable: false),
                    RegistrosComErro = table.Column<int>(type: "int", nullable: false),
                    IniciadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    FinalizadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PayloadResumoJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportacaoLote", x => x.Id);
                    table.CheckConstraint("CK_ImportacaoLote_Contadores", "[TotalRegistros] >= 0 AND [RegistrosCriados] >= 0 AND [RegistrosAtualizados] >= 0 AND [RegistrosIgnorados] >= 0 AND [RegistrosComErro] >= 0");
                    table.CheckConstraint("CK_ImportacaoLote_FormatoArquivo", "[FormatoArquivo] IN ('JSONL','XLSX','CSV')");
                    table.CheckConstraint("CK_ImportacaoLote_Status", "[Status] IN (1,2,3,4,5)");
                    table.ForeignKey(
                        name: "FK_ImportacaoLote_Fonte_FonteId",
                        column: x => x.FonteId,
                        principalTable: "Fonte",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ImportacaoLote_Usuario_ImportadoPorUsuarioId",
                        column: x => x.ImportadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "InsightGerado",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TipoInsight = table.Column<int>(type: "int", nullable: false),
                    FonteInsight = table.Column<int>(type: "int", nullable: false),
                    RegraCodigo = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Mensagem = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PeriodoInicio = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    PeriodoFim = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    NivelPrioridade = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    DataGeracao = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LidoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InsightGerado", x => x.Id);
                    table.CheckConstraint("CK_InsightGerado_FonteInsight", "[FonteInsight] IN (1,2,3)");
                    table.CheckConstraint("CK_InsightGerado_NivelPrioridade", "[NivelPrioridade] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_InsightGerado_TipoInsight", "[TipoInsight] IN (1,2,3,4,5,6)");
                    table.ForeignKey(
                        name: "FK_InsightGerado_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Lembrete",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    ModuloDestino = table.Column<int>(type: "int", nullable: false),
                    Recorrencia = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    Titulo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Horario = table.Column<TimeSpan>(type: "time(0)", precision: 0, nullable: false),
                    DiasSemana = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ReferenciaTipo = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReferenciaId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CriadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lembrete", x => x.Id);
                    table.CheckConstraint("CK_Lembrete_ModuloDestino", "[ModuloDestino] IN (1,2,3,4,5)");
                    table.CheckConstraint("CK_Lembrete_Recorrencia", "[Recorrencia] IN (1,2)");
                    table.ForeignKey(
                        name: "FK_Lembrete_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LogAuditoria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Entidade = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EntidadeId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Acao = table.Column<int>(type: "int", nullable: false),
                    Origem = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DataHora = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    AntesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DepoisJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LogAuditoria", x => x.Id);
                    table.CheckConstraint("CK_LogAuditoria_Acao", "[Acao] IN (1,2,3,4,5,6,7,8)");
                    table.ForeignKey(
                        name: "FK_LogAuditoria_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Medicamento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Dose = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Frequencia = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    HorarioPadrao = table.Column<TimeSpan>(type: "time(0)", precision: 0, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medicamento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Medicamento_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MetaHabito",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TipoHabito = table.Column<int>(type: "int", nullable: false),
                    ValorAlvo = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Periodicidade = table.Column<int>(type: "int", nullable: false),
                    DataInicioVigencia = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DataFimVigencia = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    Ativa = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetaHabito", x => x.Id);
                    table.CheckConstraint("CK_MetaHabito_Periodicidade", "[Periodicidade] IN (1,2,3,4)");
                    table.CheckConstraint("CK_MetaHabito_TipoHabito", "[TipoHabito] IN (1,2,3,4,5)");
                    table.CheckConstraint("CK_MetaHabito_ValorAlvo", "[ValorAlvo] > 0");
                    table.ForeignKey(
                        name: "FK_MetaHabito_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PerfilSaude",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    PesoKg = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    AlturaCm = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    ObjetivoPrincipal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Preferencias = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilSaude", x => x.Id);
                    table.CheckConstraint("CK_PerfilSaude_AlturaCm", "[AlturaCm] IS NULL OR [AlturaCm] > 0");
                    table.CheckConstraint("CK_PerfilSaude_PesoKg", "[PesoKg] IS NULL OR [PesoKg] > 0");
                    table.ForeignKey(
                        name: "FK_PerfilSaude_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistroAgua",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    DataHoraRegistro = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    VolumeMl = table.Column<int>(type: "int", nullable: false),
                    OrigemRegistro = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroAgua", x => x.Id);
                    table.CheckConstraint("CK_RegistroAgua_OrigemRegistro", "[OrigemRegistro] IN (1,2,3,4)");
                    table.CheckConstraint("CK_RegistroAgua_VolumeMl", "[VolumeMl] > 0");
                    table.ForeignKey(
                        name: "FK_RegistroAgua_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistroRefeicao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    DataHoraRegistro = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Descricao = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    FotoUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Classificacao = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    FonteClassificacao = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    OrigemRegistro = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    NivelConfianca = table.Column<float>(type: "real", nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroRefeicao", x => x.Id);
                    table.CheckConstraint("CK_RegistroRefeicao_Classificacao", "[Classificacao] IN (0,1,2,3)");
                    table.CheckConstraint("CK_RegistroRefeicao_FonteClassificacao", "[FonteClassificacao] IN (1,2,3)");
                    table.CheckConstraint("CK_RegistroRefeicao_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                    table.CheckConstraint("CK_RegistroRefeicao_OrigemRegistro", "[OrigemRegistro] IN (1,2,3,4)");
                    table.ForeignKey(
                        name: "FK_RegistroRefeicao_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistroSono",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    InicioSono = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    FimSono = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    DuracaoMinutos = table.Column<int>(type: "int", nullable: false),
                    OrigemRegistro = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    QualidadeSono = table.Column<int>(type: "int", nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroSono", x => x.Id);
                    table.CheckConstraint("CK_RegistroSono_DuracaoMinutos", "[DuracaoMinutos] > 0");
                    table.CheckConstraint("CK_RegistroSono_OrigemRegistro", "[OrigemRegistro] IN (1,2,3,4)");
                    table.CheckConstraint("CK_RegistroSono_Periodo", "[FimSono] > [InicioSono]");
                    table.CheckConstraint("CK_RegistroSono_QualidadeSono", "[QualidadeSono] IS NULL OR [QualidadeSono] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_RegistroSono_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AlimentoFonte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AlimentoId = table.Column<int>(type: "int", nullable: false),
                    FonteId = table.Column<int>(type: "int", nullable: false),
                    ImportacaoLoteId = table.Column<int>(type: "int", nullable: false),
                    CodigoExterno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    UrlOrigem = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    NomeOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    GrupoOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    TipoAlimentoOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    NomeCientificoOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    TextoLista = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    PayloadBruto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HashOrigem = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ImportadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlimentoFonte", x => x.Id);
                    table.CheckConstraint("CK_AlimentoFonte_PayloadBruto", "ISJSON([PayloadBruto]) = 1");
                    table.ForeignKey(
                        name: "FK_AlimentoFonte_Alimento_AlimentoId",
                        column: x => x.AlimentoId,
                        principalTable: "Alimento",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AlimentoFonte_Fonte_FonteId",
                        column: x => x.FonteId,
                        principalTable: "Fonte",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AlimentoFonte_ImportacaoLote_ImportacaoLoteId",
                        column: x => x.ImportacaoLoteId,
                        principalTable: "ImportacaoLote",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NutrienteFonte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NutrienteId = table.Column<int>(type: "int", nullable: false),
                    FonteId = table.Column<int>(type: "int", nullable: false),
                    ImportacaoLoteId = table.Column<int>(type: "int", nullable: false),
                    CodigoExterno = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    NomeOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    UnidadeOrigem = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    GrupoOriginal = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    PayloadBruto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HashOrigem = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ImportadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NutrienteFonte", x => x.Id);
                    table.CheckConstraint("CK_NutrienteFonte_PayloadBruto", "ISJSON([PayloadBruto]) = 1");
                    table.ForeignKey(
                        name: "FK_NutrienteFonte_Fonte_FonteId",
                        column: x => x.FonteId,
                        principalTable: "Fonte",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NutrienteFonte_ImportacaoLote_ImportacaoLoteId",
                        column: x => x.ImportacaoLoteId,
                        principalTable: "ImportacaoLote",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NutrienteFonte_Nutriente_NutrienteId",
                        column: x => x.NutrienteId,
                        principalTable: "Nutriente",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Notificacao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    LembreteId = table.Column<int>(type: "int", nullable: true),
                    Canal = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Mensagem = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    DataHoraEnvio = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LidaEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificacao", x => x.Id);
                    table.CheckConstraint("CK_Notificacao_Canal", "[Canal] IN (1,2,3)");
                    table.CheckConstraint("CK_Notificacao_Status", "[Status] IN (1,2,3,4)");
                    table.ForeignKey(
                        name: "FK_Notificacao_Lembrete_LembreteId",
                        column: x => x.LembreteId,
                        principalTable: "Lembrete",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notificacao_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnaliseImagemRefeicao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistroRefeicaoId = table.Column<int>(type: "int", nullable: false),
                    ImagemUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    DescricaoExtraida = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ModeloIA = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    NivelConfianca = table.Column<float>(type: "real", nullable: false),
                    DataAnalise = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnaliseImagemRefeicao", x => x.Id);
                    table.CheckConstraint("CK_AnaliseImagemRefeicao_NivelConfianca", "[NivelConfianca] >= 0 AND [NivelConfianca] <= 1");
                    table.ForeignKey(
                        name: "FK_AnaliseImagemRefeicao_RegistroRefeicao_RegistroRefeicaoId",
                        column: x => x.RegistroRefeicaoId,
                        principalTable: "RegistroRefeicao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistroRefeicaoItem",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistroRefeicaoId = table.Column<int>(type: "int", nullable: false),
                    AlimentoId = table.Column<int>(type: "int", nullable: true),
                    Descricao = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Calorias = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Carboidratos = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Proteinas = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Gorduras = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Fibras = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Sodio = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Acucares = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    FonteDados = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Manual"),
                    NivelConfianca = table.Column<float>(type: "real", nullable: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroRefeicaoItem", x => x.Id);
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Acucares", "[Acucares] IS NULL OR [Acucares] >= 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Calorias", "[Calorias] IS NULL OR [Calorias] >= 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Carboidratos", "[Carboidratos] IS NULL OR [Carboidratos] >= 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Fibras", "[Fibras] IS NULL OR [Fibras] >= 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_FonteDados", "[FonteDados] IN ('Manual','TBCA','OpenFoodFacts','IA')");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Gorduras", "[Gorduras] IS NULL OR [Gorduras] >= 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Proteinas", "[Proteinas] IS NULL OR [Proteinas] >= 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Quantidade", "[Quantidade] > 0");
                    table.CheckConstraint("CK_RegistroRefeicaoItem_Sodio", "[Sodio] IS NULL OR [Sodio] >= 0");
                    table.ForeignKey(
                        name: "FK_RegistroRefeicaoItem_Alimento_AlimentoId",
                        column: x => x.AlimentoId,
                        principalTable: "Alimento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RegistroRefeicaoItem_RegistroRefeicao_RegistroRefeicaoId",
                        column: x => x.RegistroRefeicaoId,
                        principalTable: "RegistroRefeicao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AlimentoNutriente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AlimentoId = table.Column<int>(type: "int", nullable: false),
                    NutrienteId = table.Column<int>(type: "int", nullable: false),
                    FontePrincipalId = table.Column<int>(type: "int", nullable: false),
                    ImportacaoLoteId = table.Column<int>(type: "int", nullable: true),
                    AlimentoFonteId = table.Column<int>(type: "int", nullable: true),
                    NutrienteFonteId = table.Column<int>(type: "int", nullable: true),
                    QuantidadePor100g = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    QuantidadePorPorcao = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    PorcaoDescricao = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    PossuiTrace = table.Column<bool>(type: "bit", nullable: false),
                    NivelConfianca = table.Column<float>(type: "real", nullable: true),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    Ativo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Observacoes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlimentoNutriente", x => x.Id);
                    table.CheckConstraint("CK_AlimentoNutriente_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                    table.CheckConstraint("CK_AlimentoNutriente_QuantidadePor100g", "[QuantidadePor100g] IS NULL OR [QuantidadePor100g] >= 0");
                    table.CheckConstraint("CK_AlimentoNutriente_QuantidadePorPorcao", "[QuantidadePorPorcao] IS NULL OR [QuantidadePorPorcao] >= 0");
                    table.ForeignKey(
                        name: "FK_AlimentoNutriente_AlimentoFonte_AlimentoFonteId",
                        column: x => x.AlimentoFonteId,
                        principalTable: "AlimentoFonte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_AlimentoNutriente_Alimento_AlimentoId",
                        column: x => x.AlimentoId,
                        principalTable: "Alimento",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AlimentoNutriente_Fonte_FontePrincipalId",
                        column: x => x.FontePrincipalId,
                        principalTable: "Fonte",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AlimentoNutriente_ImportacaoLote_ImportacaoLoteId",
                        column: x => x.ImportacaoLoteId,
                        principalTable: "ImportacaoLote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_AlimentoNutriente_NutrienteFonte_NutrienteFonteId",
                        column: x => x.NutrienteFonteId,
                        principalTable: "NutrienteFonte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_AlimentoNutriente_Nutriente_NutrienteId",
                        column: x => x.NutrienteId,
                        principalTable: "Nutriente",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AlimentoNutrienteFonte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AlimentoFonteId = table.Column<int>(type: "int", nullable: false),
                    NutrienteFonteId = table.Column<int>(type: "int", nullable: false),
                    ImportacaoLoteId = table.Column<int>(type: "int", nullable: false),
                    ValorOriginal = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EhTrace = table.Column<bool>(type: "bit", nullable: false),
                    ValorNumerico = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    BaseQuantidade = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false, defaultValue: 100m),
                    BaseUnidade = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, defaultValue: "g"),
                    ReferenciaDescricao = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    QuantidadePor100g = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    QuantidadePorPorcao = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    PayloadBruto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImportadoEm = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlimentoNutrienteFonte", x => x.Id);
                    table.CheckConstraint("CK_AlimentoNutrienteFonte_BaseQuantidade", "[BaseQuantidade] > 0");
                    table.CheckConstraint("CK_AlimentoNutrienteFonte_PayloadBruto", "[PayloadBruto] IS NULL OR ISJSON([PayloadBruto]) = 1");
                    table.CheckConstraint("CK_AlimentoNutrienteFonte_QuantidadePor100g", "[QuantidadePor100g] IS NULL OR [QuantidadePor100g] >= 0");
                    table.CheckConstraint("CK_AlimentoNutrienteFonte_QuantidadePorPorcao", "[QuantidadePorPorcao] IS NULL OR [QuantidadePorPorcao] >= 0");
                    table.CheckConstraint("CK_AlimentoNutrienteFonte_ValorNumerico", "[ValorNumerico] IS NULL OR [ValorNumerico] >= 0");
                    table.ForeignKey(
                        name: "FK_AlimentoNutrienteFonte_AlimentoFonte_AlimentoFonteId",
                        column: x => x.AlimentoFonteId,
                        principalTable: "AlimentoFonte",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AlimentoNutrienteFonte_ImportacaoLote_ImportacaoLoteId",
                        column: x => x.ImportacaoLoteId,
                        principalTable: "ImportacaoLote",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AlimentoNutrienteFonte_NutrienteFonte_NutrienteFonteId",
                        column: x => x.NutrienteFonteId,
                        principalTable: "NutrienteFonte",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RegistroRefeicaoItemNutriente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistroRefeicaoItemId = table.Column<int>(type: "int", nullable: false),
                    NutrienteId = table.Column<int>(type: "int", nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroRefeicaoItemNutriente", x => x.Id);
                    table.CheckConstraint("CK_RegistroRefeicaoItemNutriente_Quantidade", "[Quantidade] >= 0");
                    table.ForeignKey(
                        name: "FK_RegistroRefeicaoItemNutriente_Nutriente_NutrienteId",
                        column: x => x.NutrienteId,
                        principalTable: "Nutriente",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RegistroRefeicaoItemNutriente_RegistroRefeicaoItem_RegistroRefeicaoItemId",
                        column: x => x.RegistroRefeicaoItemId,
                        principalTable: "RegistroRefeicaoItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Alimento_CodigoBarras",
                table: "Alimento",
                column: "CodigoBarras",
                unique: true,
                filter: "[CodigoBarras] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Alimento_Nome",
                table: "Alimento",
                column: "Nome");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoFonte_AlimentoId",
                table: "AlimentoFonte",
                column: "AlimentoId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoFonte_FonteId_CodigoExterno",
                table: "AlimentoFonte",
                columns: new[] { "FonteId", "CodigoExterno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoFonte_FonteId_HashOrigem",
                table: "AlimentoFonte",
                columns: new[] { "FonteId", "HashOrigem" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoFonte_ImportacaoLoteId",
                table: "AlimentoFonte",
                column: "ImportacaoLoteId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_AlimentoFonteId",
                table: "AlimentoNutriente",
                column: "AlimentoFonteId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_AlimentoId_NutrienteId",
                table: "AlimentoNutriente",
                columns: new[] { "AlimentoId", "NutrienteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_FontePrincipalId",
                table: "AlimentoNutriente",
                column: "FontePrincipalId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_ImportacaoLoteId",
                table: "AlimentoNutriente",
                column: "ImportacaoLoteId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_NutrienteFonteId",
                table: "AlimentoNutriente",
                column: "NutrienteFonteId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutriente_NutrienteId",
                table: "AlimentoNutriente",
                column: "NutrienteId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutrienteFonte_AlimentoFonteId_NutrienteFonteId",
                table: "AlimentoNutrienteFonte",
                columns: new[] { "AlimentoFonteId", "NutrienteFonteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutrienteFonte_ImportacaoLoteId",
                table: "AlimentoNutrienteFonte",
                column: "ImportacaoLoteId");

            migrationBuilder.CreateIndex(
                name: "IX_AlimentoNutrienteFonte_NutrienteFonteId",
                table: "AlimentoNutrienteFonte",
                column: "NutrienteFonteId");

            migrationBuilder.CreateIndex(
                name: "IX_AnaliseImagemRefeicao_RegistroRefeicaoId_DataAnalise",
                table: "AnaliseImagemRefeicao",
                columns: new[] { "RegistroRefeicaoId", "DataAnalise" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CacheNutricional_AlimentoId",
                table: "CacheNutricional",
                column: "AlimentoId");

            migrationBuilder.CreateIndex(
                name: "IX_CacheNutricional_FonteId_ChaveBusca",
                table: "CacheNutricional",
                columns: new[] { "FonteId", "ChaveBusca" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Fonte_Codigo",
                table: "Fonte",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportacaoLote_FonteId_ArquivoHash",
                table: "ImportacaoLote",
                columns: new[] { "FonteId", "ArquivoHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportacaoLote_FonteId_IniciadoEm",
                table: "ImportacaoLote",
                columns: new[] { "FonteId", "IniciadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportacaoLote_ImportadoPorUsuarioId",
                table: "ImportacaoLote",
                column: "ImportadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_InsightGerado_UsuarioId_DataGeracao",
                table: "InsightGerado",
                columns: new[] { "UsuarioId", "DataGeracao" });

            migrationBuilder.CreateIndex(
                name: "IX_Lembrete_UsuarioId_Ativo",
                table: "Lembrete",
                columns: new[] { "UsuarioId", "Ativo" });

            migrationBuilder.CreateIndex(
                name: "IX_LogAuditoria_UsuarioId_DataHora",
                table: "LogAuditoria",
                columns: new[] { "UsuarioId", "DataHora" });

            migrationBuilder.CreateIndex(
                name: "IX_Medicamento_UsuarioId_Nome",
                table: "Medicamento",
                columns: new[] { "UsuarioId", "Nome" });

            migrationBuilder.CreateIndex(
                name: "IX_MetaHabito_UsuarioId_TipoHabito",
                table: "MetaHabito",
                columns: new[] { "UsuarioId", "TipoHabito" },
                unique: true,
                filter: "[Ativa] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Notificacao_LembreteId",
                table: "Notificacao",
                column: "LembreteId");

            migrationBuilder.CreateIndex(
                name: "IX_Notificacao_UsuarioId_DataHoraEnvio",
                table: "Notificacao",
                columns: new[] { "UsuarioId", "DataHoraEnvio" });

            migrationBuilder.CreateIndex(
                name: "IX_Nutriente_Codigo",
                table: "Nutriente",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NutrienteFonte_FonteId_CodigoExterno",
                table: "NutrienteFonte",
                columns: new[] { "FonteId", "CodigoExterno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NutrienteFonte_FonteId_HashOrigem",
                table: "NutrienteFonte",
                columns: new[] { "FonteId", "HashOrigem" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NutrienteFonte_ImportacaoLoteId",
                table: "NutrienteFonte",
                column: "ImportacaoLoteId");

            migrationBuilder.CreateIndex(
                name: "IX_NutrienteFonte_NutrienteId",
                table: "NutrienteFonte",
                column: "NutrienteId");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilSaude_UsuarioId",
                table: "PerfilSaude",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistroAgua_UsuarioId_DataHoraRegistro",
                table: "RegistroAgua",
                columns: new[] { "UsuarioId", "DataHoraRegistro" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicao_UsuarioId_DataHoraRegistro",
                table: "RegistroRefeicao",
                columns: new[] { "UsuarioId", "DataHoraRegistro" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItem_AlimentoId",
                table: "RegistroRefeicaoItem",
                column: "AlimentoId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItem_RegistroRefeicaoId",
                table: "RegistroRefeicaoItem",
                column: "RegistroRefeicaoId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItemNutriente_NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                column: "NutrienteId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistroRefeicaoItemNutriente_RegistroRefeicaoItemId_NutrienteId",
                table: "RegistroRefeicaoItemNutriente",
                columns: new[] { "RegistroRefeicaoItemId", "NutrienteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistroSono_UsuarioId_InicioSono",
                table: "RegistroSono",
                columns: new[] { "UsuarioId", "InicioSono" });

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_AspNetUserId",
                table: "Usuario",
                column: "AspNetUserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlimentoNutriente");

            migrationBuilder.DropTable(
                name: "AlimentoNutrienteFonte");

            migrationBuilder.DropTable(
                name: "AnaliseImagemRefeicao");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "CacheNutricional");

            migrationBuilder.DropTable(
                name: "InsightGerado");

            migrationBuilder.DropTable(
                name: "LogAuditoria");

            migrationBuilder.DropTable(
                name: "Medicamento");

            migrationBuilder.DropTable(
                name: "MetaHabito");

            migrationBuilder.DropTable(
                name: "Notificacao");

            migrationBuilder.DropTable(
                name: "PerfilSaude");

            migrationBuilder.DropTable(
                name: "RegistroAgua");

            migrationBuilder.DropTable(
                name: "RegistroRefeicaoItemNutriente");

            migrationBuilder.DropTable(
                name: "RegistroSono");

            migrationBuilder.DropTable(
                name: "AlimentoFonte");

            migrationBuilder.DropTable(
                name: "NutrienteFonte");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "Lembrete");

            migrationBuilder.DropTable(
                name: "RegistroRefeicaoItem");

            migrationBuilder.DropTable(
                name: "ImportacaoLote");

            migrationBuilder.DropTable(
                name: "Nutriente");

            migrationBuilder.DropTable(
                name: "Alimento");

            migrationBuilder.DropTable(
                name: "RegistroRefeicao");

            migrationBuilder.DropTable(
                name: "Fonte");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "AspNetUsers");
        }
    }
}
