using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Nutricao;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Entities.Sistema;
using MoveMind.Util.Enums;

#pragma warning disable CS0618 // Mantem o mapeamento legado de check constraints sem alterar o schema nesta sprint.

namespace MoveMind.DAO.Data
{
    public partial class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext()
        {
        }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios => Set<Usuario>();
        public DbSet<PerfilSaude> PerfisSaude => Set<PerfilSaude>();
        public DbSet<MetaHabito> MetasHabito => Set<MetaHabito>();
        public DbSet<PrioridadeHabito> PrioridadesHabito => Set<PrioridadeHabito>();
        public DbSet<RegistroAgua> RegistrosAgua => Set<RegistroAgua>();
        public DbSet<RegistroSono> RegistrosSono => Set<RegistroSono>();
        public DbSet<Medicamento> Medicamentos => Set<Medicamento>();
        public DbSet<Lembrete> Lembretes => Set<Lembrete>();
        public DbSet<Notificacao> Notificacoes => Set<Notificacao>();
        public DbSet<InstalacaoPush> InstalacoesPush => Set<InstalacaoPush>();
        public DbSet<InsightGerado> InsightsGerados => Set<InsightGerado>();
        public DbSet<LogAuditoria> LogsAuditoria => Set<LogAuditoria>();
        public DbSet<Fonte> Fontes => Set<Fonte>();
        public DbSet<ImportacaoLote> ImportacoesLote => Set<ImportacaoLote>();
        public DbSet<Nutriente> Nutrientes => Set<Nutriente>();
        public DbSet<Alimento> Alimentos => Set<Alimento>();
        public DbSet<AlimentoTermoBusca> AlimentosTermosBusca => Set<AlimentoTermoBusca>();
        public DbSet<AlimentoFonte> AlimentosFonte => Set<AlimentoFonte>();
        public DbSet<NutrienteFonte> NutrientesFonte => Set<NutrienteFonte>();
        public DbSet<AlimentoNutrienteFonte> AlimentosNutrientesFonte => Set<AlimentoNutrienteFonte>();
        public DbSet<AlimentoNutriente> AlimentosNutrientes => Set<AlimentoNutriente>();
        public DbSet<CacheNutricional> CachesNutricionais => Set<CacheNutricional>();
        public DbSet<RegistroRefeicao> RegistrosRefeicao => Set<RegistroRefeicao>();
        public DbSet<RegistroRefeicaoItem> RegistrosRefeicaoItem => Set<RegistroRefeicaoItem>();
        public DbSet<RegistroRefeicaoItemNutriente> RegistrosRefeicaoItemNutriente => Set<RegistroRefeicaoItemNutriente>();
        public DbSet<AnaliseImagemRefeicao> AnalisesImagemRefeicao => Set<AnaliseImagemRefeicao>();
        public DbSet<Log> Logs => Set<Log>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                var configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json")
                    .Build();

                var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

                optionsBuilder.UseSqlServer(configuration.GetConnectionString(environmentName));
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureIdentity(modelBuilder);
            ConfigureAuth(modelBuilder);
            ConfigureSaude(modelBuilder);
            ConfigureMetasAlimentacao(modelBuilder);
            ConfigureRegistros(modelBuilder);
            ConfigureNutricao(modelBuilder);
            ConfigureSistema(modelBuilder);

            OnModelCreatingPartial(modelBuilder);
        }

        private static void ConfigureSistema(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Log>(entity =>
            {
                entity.ToTable("Log");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Message).HasColumnType("nvarchar(max)");
                entity.Property(e => e.MessageTemplate).HasColumnType("nvarchar(max)");
                entity.Property(e => e.Level).HasMaxLength(128);
                entity.Property(e => e.TimeStamp).HasColumnType("datetime");
                entity.Property(e => e.Exception).HasColumnType("nvarchar(max)");
                entity.Property(e => e.Properties).HasColumnType("xml");
            });
        }

        private static void ConfigureIdentity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.ToTable("Usuario");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.AspNetUserId).HasMaxLength(450).IsRequired();
                entity.Property(e => e.NomeCompleto).HasMaxLength(255).IsRequired();
                entity.Property(e => e.NomeSocial).HasMaxLength(255);
                entity.Property(e => e.DataNascimento).HasColumnType("date");
                entity.Property(e => e.FotoUrl).HasMaxLength(2048);
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.DataCadastro).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.UltimoAcessoEm).HasPrecision(0);

                entity.HasIndex(e => e.AspNetUserId).IsUnique();

                entity.HasOne(e => e.AspNetUser)
                    .WithOne(e => e.Usuario)
                    .HasForeignKey<Usuario>(e => e.AspNetUserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureSaude(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<PerfilSaude>(entity =>
            {
                entity.ToTable("PerfilSaude");
                entity.Property(e => e.PesoKg).HasPrecision(10, 2);
                entity.Property(e => e.AlturaCm).HasPrecision(10, 2);
                entity.Property(e => e.ObjetivoPrincipal).HasMaxLength(255);
                entity.Property(e => e.Preferencias).HasMaxLength(512);
                entity.Property(e => e.PreferenciasUso).HasMaxLength(512);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.Property(e => e.AtualizadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => e.UsuarioId).IsUnique();
                entity.HasCheckConstraint("CK_PerfilSaude_PesoKg", "[PesoKg] IS NULL OR [PesoKg] > 0");
                entity.HasCheckConstraint("CK_PerfilSaude_AlturaCm", "[AlturaCm] IS NULL OR [AlturaCm] > 0");
                entity.HasOne(e => e.Usuario).WithOne(e => e.PerfilSaude).HasForeignKey<PerfilSaude>(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PrioridadeHabito>(entity =>
            {
                entity.ToTable("PrioridadeHabito");
                entity.HasIndex(e => new { e.UsuarioId, e.TipoHabito }).IsUnique();
                entity.HasCheckConstraint("CK_PrioridadeHabito_TipoHabito", "[TipoHabito] IN (1,2,3)");
                entity.HasOne(e => e.Usuario).WithMany(e => e.PrioridadesHabito)
                    .HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MetaHabito>(entity =>
            {
                entity.ToTable("MetaHabito");
                entity.Property(e => e.ValorAlvo).HasPrecision(10, 2);
                entity.Property(e => e.Unidade).HasMaxLength(50).IsRequired();
                entity.Property(e => e.DataInicioVigencia).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.DataFimVigencia).HasPrecision(0);
                entity.Property(e => e.Ativa).HasDefaultValue(true);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => new { e.UsuarioId, e.TipoHabito, e.DataInicioVigencia }).IsUnique();
                entity.HasCheckConstraint("CK_MetaHabito_TipoHabito", "[TipoHabito] IN (1,2,3,4,5)");
                entity.HasCheckConstraint("CK_MetaHabito_Periodicidade", "[Periodicidade] IN (1,2,3,4)");
                entity.HasCheckConstraint("CK_MetaHabito_ValorAlvo", "[ValorAlvo] > 0");
                entity.HasOne(e => e.Usuario).WithMany(e => e.MetasHabito).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Medicamento>(entity =>
            {
                entity.ToTable("Medicamento");
                entity.Property(e => e.Nome).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Dose).HasMaxLength(128).IsRequired();
                entity.Property(e => e.Frequencia).HasMaxLength(128).IsRequired();
                entity.Property(e => e.HorarioPadrao).HasPrecision(0);
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => new { e.UsuarioId, e.Nome });
                entity.HasOne(e => e.Usuario).WithMany(e => e.Medicamentos).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Lembrete>(entity =>
            {
                entity.ToTable("Lembrete");
                entity.Property(e => e.Recorrencia).HasDefaultValue(RecorrenciaLembrete.Recorrente);
                entity.Property(e => e.Titulo).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Mensagem).HasMaxLength(512);
                entity.Property(e => e.Horario).HasPrecision(0);
                entity.Property(e => e.VersaoAgenda).IsConcurrencyToken();
                entity.HasOne(e => e.Medicamento).WithOne().HasForeignKey<Lembrete>(e => e.MedicamentoId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasIndex(e => new { e.UsuarioId, e.ChaveCadastro }).IsUnique()
                    .HasFilter("[ChaveCadastro] IS NOT NULL");
                entity.HasIndex(e => e.ProximoEnvioEmUtc).HasFilter("[ProximoEnvioEmUtc] IS NOT NULL");
                entity.Property(e => e.DiasSemana).HasMaxLength(64).IsRequired();
                entity.Property(e => e.ReferenciaTipo).HasMaxLength(128);
                entity.Property(e => e.ReferenciaId).HasMaxLength(128);
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.CriadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => new { e.UsuarioId, e.Ativo });
                entity.HasCheckConstraint("CK_Lembrete_ModuloDestino", "[ModuloDestino] IN (1,2,3,4,5)");
                entity.HasCheckConstraint("CK_Lembrete_Recorrencia", "[Recorrencia] IN (1,2)");
                entity.HasOne(e => e.Usuario).WithMany(e => e.Lembretes).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Notificacao>(entity =>
            {
                entity.ToTable("Notificacao");
                entity.Property(e => e.Titulo).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Mensagem).HasMaxLength(512).IsRequired();
                entity.Property(e => e.DataHoraEnvio).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.LidaEm).HasPrecision(0);
                entity.Property(e => e.ArquivadaEm).HasPrecision(0);
                entity.Property(e => e.TipoPush).HasMaxLength(32).IsUnicode(false);
                entity.HasIndex(e => new { e.UsuarioId, e.Canal, e.ArquivadaEm, e.Id });
                entity.HasIndex(e => new { e.UsuarioId, e.DataHoraEnvio });
                entity.HasCheckConstraint("CK_Notificacao_Canal", "[Canal] IN (1,2,3)");
                entity.HasCheckConstraint("CK_Notificacao_Status", "[Status] IN (1,2,3,4)");
                entity.HasOne(e => e.Usuario).WithMany(e => e.Notificacoes).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Lembrete).WithMany(e => e.Notificacoes).HasForeignKey(e => e.LembreteId).OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<InstalacaoPush>(entity =>
            {
                entity.ToTable("InstalacaoPush");
                entity.Property(e => e.Id).ValueGeneratedNever();
                entity.Property(e => e.Fid).HasMaxLength(128).IsUnicode(false).UseCollation("Latin1_General_100_BIN2").IsRequired();
                entity.Property(e => e.Versao).IsRowVersion();
                entity.HasIndex(e => e.Fid).IsUnique();
                entity.HasIndex(e => new { e.UsuarioId, e.Ativa, e.AtualizadaEmUtc });
                entity.HasOne(e => e.Usuario).WithMany().HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<InsightGerado>(entity =>
            {
                entity.ToTable("InsightGerado");
                entity.Property(e => e.RegraCodigo).HasMaxLength(128);
                entity.Property(e => e.Mensagem).HasMaxLength(1000).IsRequired();
                entity.Property(e => e.PeriodoInicio).HasPrecision(0);
                entity.Property(e => e.PeriodoFim).HasPrecision(0);
                entity.Property(e => e.NivelPrioridade).HasDefaultValue(1);
                entity.Property(e => e.DataGeracao).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.LidoEm).HasPrecision(0);
                entity.HasIndex(e => new { e.UsuarioId, e.DataGeracao });
                entity.HasCheckConstraint("CK_InsightGerado_TipoInsight", "[TipoInsight] IN (1,2,3,4,5,6)");
                entity.HasCheckConstraint("CK_InsightGerado_FonteInsight", "[FonteInsight] IN (1,2,3)");
                entity.HasCheckConstraint("CK_InsightGerado_NivelPrioridade", "[NivelPrioridade] BETWEEN 1 AND 5");
                entity.HasOne(e => e.Usuario).WithMany(e => e.InsightsGerados).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<LogAuditoria>(entity =>
            {
                entity.ToTable("LogAuditoria");
                entity.Property(e => e.Entidade).HasMaxLength(128).IsRequired();
                entity.Property(e => e.EntidadeId).HasMaxLength(128).IsRequired();
                entity.Property(e => e.Origem).HasMaxLength(50).IsRequired();
                entity.Property(e => e.DataHora).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.Ip).HasMaxLength(64);
                entity.Property(e => e.UserAgent).HasMaxLength(512);
                entity.Property(e => e.CorrelationId).HasMaxLength(128);
                entity.HasIndex(e => new { e.UsuarioId, e.DataHora });
                entity.HasCheckConstraint("CK_LogAuditoria_Acao", "[Acao] IN (1,2,3,4,5,6,7,8)");
                entity.HasOne(e => e.Usuario).WithMany(e => e.LogsAuditoria).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigureRegistros(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RegistroAgua>(entity =>
            {
                entity.ToTable("RegistroAgua");
                entity.Property(e => e.DataHoraRegistro).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.OrigemRegistro).HasDefaultValue(OrigemRegistro.Manual);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => new { e.UsuarioId, e.DataHoraRegistro });
                entity.HasCheckConstraint("CK_RegistroAgua_VolumeMl", "[VolumeMl] > 0");
                entity.HasCheckConstraint("CK_RegistroAgua_OrigemRegistro", "[OrigemRegistro] IN (1,2,3,4)");
                entity.HasOne(e => e.Usuario).WithMany(e => e.RegistrosAgua).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RegistroSono>(entity =>
            {
                entity.ToTable("RegistroSono");
                entity.Property(e => e.InicioSono).HasPrecision(0);
                entity.Property(e => e.FimSono).HasPrecision(0);
                entity.Property(e => e.OrigemRegistro).HasDefaultValue(OrigemRegistro.Manual);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => new { e.UsuarioId, e.InicioSono });
                entity.HasCheckConstraint("CK_RegistroSono_DuracaoMinutos", "[DuracaoMinutos] > 0");
                entity.HasCheckConstraint("CK_RegistroSono_OrigemRegistro", "[OrigemRegistro] IN (1,2,3,4)");
                entity.HasCheckConstraint("CK_RegistroSono_QualidadeSono", "[QualidadeSono] IS NULL OR [QualidadeSono] BETWEEN 1 AND 5");
                entity.HasCheckConstraint("CK_RegistroSono_Periodo", "[FimSono] > [InicioSono]");
                entity.HasOne(e => e.Usuario).WithMany(e => e.RegistrosSono).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RegistroRefeicao>(entity =>
            {
                entity.ToTable("RegistroRefeicao");
                entity.Property(e => e.DataHoraRegistro).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.Descricao).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Categoria).HasMaxLength(255);
                entity.Property(e => e.FotoUrl).HasMaxLength(2048);
                entity.Property(e => e.FotoObjeto).HasMaxLength(512);
                entity.Property(e => e.HashConteudo).HasMaxLength(64);
                entity.Property(e => e.Versao).IsConcurrencyToken();
                entity.HasIndex(e => new { e.UsuarioId, e.IdRequisicao }).IsUnique().HasFilter("[IdRequisicao] IS NOT NULL");
                entity.Property(e => e.Classificacao).HasDefaultValue(ClassificacaoRefeicao.NaoClassificada);
                entity.Property(e => e.FonteClassificacao).HasDefaultValue(FonteClassificacao.IA);
                entity.Property(e => e.OrigemRegistro).HasDefaultValue(OrigemRegistro.Manual);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => new { e.UsuarioId, e.DataHoraRegistro });
                entity.HasCheckConstraint("CK_RegistroRefeicao_Classificacao", "[Classificacao] IN (0,1,2,3)");
                entity.HasCheckConstraint("CK_RegistroRefeicao_FonteClassificacao", "[FonteClassificacao] IN (1,2,3)");
                entity.HasCheckConstraint("CK_RegistroRefeicao_OrigemRegistro", "[OrigemRegistro] IN (1,2,3,4)");
                entity.HasCheckConstraint("CK_RegistroRefeicao_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                entity.HasOne(e => e.Usuario).WithMany(e => e.RegistrosRefeicao).HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RegistroRefeicaoItem>(entity =>
            {
                entity.ToTable("RegistroRefeicaoItem");
                entity.Property(e => e.Descricao).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Quantidade).HasPrecision(18, 3);
                entity.Property(e => e.Unidade).HasMaxLength(32).IsRequired();
                entity.Property(e => e.Calorias).HasPrecision(18, 6);
                entity.Property(e => e.Carboidratos).HasPrecision(18, 6);
                entity.Property(e => e.Proteinas).HasPrecision(18, 6);
                entity.Property(e => e.Gorduras).HasPrecision(18, 6);
                entity.Property(e => e.Fibras).HasPrecision(18, 6);
                entity.Property(e => e.Sodio).HasPrecision(18, 6);
                entity.Property(e => e.Acucares).HasPrecision(18, 6);
                entity.Property(e => e.FonteDados).HasMaxLength(30).HasDefaultValue("Manual").IsRequired();
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => e.RegistroRefeicaoId);
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_ProvenienciaJson", "[ProvenienciaJson] IS NULL OR ISJSON([ProvenienciaJson]) = 1");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_BaseNutricionalJson", "[BaseNutricionalJson] IS NULL OR ISJSON([BaseNutricionalJson]) = 1");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_FonteDados", "[FonteDados] IN ('Manual','TBCA','OpenFoodFacts','IA','IAEstimada')");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Quantidade", "[Quantidade] > 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Calorias", "[Calorias] IS NULL OR [Calorias] >= 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Carboidratos", "[Carboidratos] IS NULL OR [Carboidratos] >= 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Proteinas", "[Proteinas] IS NULL OR [Proteinas] >= 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Gorduras", "[Gorduras] IS NULL OR [Gorduras] >= 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Fibras", "[Fibras] IS NULL OR [Fibras] >= 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Sodio", "[Sodio] IS NULL OR [Sodio] >= 0");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItem_Acucares", "[Acucares] IS NULL OR [Acucares] >= 0");
                entity.HasOne(e => e.RegistroRefeicao).WithMany(e => e.Itens).HasForeignKey(e => e.RegistroRefeicaoId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Alimento).WithMany(e => e.RegistrosRefeicaoItem).HasForeignKey(e => e.AlimentoId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<RegistroRefeicaoItemNutriente>(entity =>
            {
                entity.ToTable("RegistroRefeicaoItemNutriente");
                entity.Property(e => e.Quantidade).HasPrecision(18, 6);
                entity.Property(e => e.Unidade).HasMaxLength(32).IsRequired();
                entity.Property(e => e.Codigo).HasMaxLength(64).IsRequired();
                entity.Property(e => e.Nome).HasMaxLength(255).IsRequired();
                entity.Property(e => e.FonteDados).HasMaxLength(30).IsRequired();
                entity.Property(e => e.QuantidadePor100g).HasPrecision(18, 6);
                entity.Property(e => e.BaseQuantidade).HasPrecision(18, 6);
                entity.Property(e => e.BaseUnidade).HasMaxLength(32).IsRequired();
                entity.HasIndex(e => new { e.RegistroRefeicaoItemId, e.Codigo }).IsUnique();
                entity.HasIndex(e => new { e.RegistroRefeicaoItemId, e.NutrienteId }).IsUnique().HasFilter("[NutrienteId] IS NOT NULL");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItemNutriente_Base", "[BaseQuantidade] > 0 AND ([QuantidadePor100g] IS NULL OR [QuantidadePor100g] >= 0)");
                entity.HasCheckConstraint("CK_RegistroRefeicaoItemNutriente_Quantidade", "[Quantidade] IS NULL OR [Quantidade] >= 0");
                entity.HasOne(e => e.RegistroRefeicaoItem).WithMany(e => e.Nutrientes).HasForeignKey(e => e.RegistroRefeicaoItemId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Nutriente).WithMany(e => e.RegistrosRefeicaoItemNutriente).HasForeignKey(e => e.NutrienteId).OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<AnaliseImagemRefeicao>(entity =>
            {
                entity.ToTable("AnaliseImagemRefeicao");
                entity.Property(e => e.VersaoFluxo).HasDefaultValue(1);
                entity.Property(e => e.EtapaProcessamento).HasMaxLength(40);
                entity.Property(e => e.ProcessamentoExpiraEmUtc).HasPrecision(0);
                entity.HasCheckConstraint("CK_AnaliseImagemRefeicao_VersaoFluxo", "[VersaoFluxo] IN (1,2)");
                entity.Property(e => e.ImagemUrl).HasMaxLength(2048);
                entity.Property(e => e.ImagemObjeto).HasMaxLength(512);
                entity.Property(e => e.ImagemContentType).HasMaxLength(32);
                entity.Property(e => e.HashConteudo).HasMaxLength(64);
                entity.Property(e => e.CodigoFalha).HasMaxLength(64);
                entity.Property(e => e.Versao).IsConcurrencyToken();
                entity.Property(e => e.ReprocessamentosJson).HasDefaultValue("[]").IsRequired();
                entity.HasIndex(e => new { e.UsuarioId, e.IdRequisicao }).IsUnique().HasFilter("[IdRequisicao] IS NOT NULL");
                entity.HasIndex(e => new { e.Estado, e.CriadaEmUtc });
                entity.HasIndex(e => new { e.ExclusaoFotoPendente, e.ProximaLimpezaEmUtc });
                entity.HasCheckConstraint("CK_AnaliseImagemRefeicao_Estado", "[Estado] IN (1,2,3,4,5,6,7,8)");
                entity.HasCheckConstraint("CK_AnaliseImagemRefeicao_Tentativas", "[Tentativas] >= 0");
                entity.HasCheckConstraint("CK_AnaliseImagemRefeicao_ReprocessamentosJson", "ISJSON([ReprocessamentosJson]) = 1");
                entity.HasCheckConstraint("CK_AnaliseImagemRefeicao_Confirmada", "[Estado] <> 5 OR [RegistroRefeicaoId] IS NOT NULL");
                entity.HasOne(e => e.Usuario).WithMany().HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.NoAction);
                entity.Property(e => e.DescricaoExtraida).HasMaxLength(1000).IsRequired();
                entity.Property(e => e.ResultadoJson).IsRequired();
                entity.Property(e => e.ModeloIA).HasMaxLength(128);
                entity.Property(e => e.DataAnalise).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => new { e.RegistroRefeicaoId, e.DataAnalise });
                entity.HasCheckConstraint("CK_AnaliseImagemRefeicao_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                entity.HasOne(e => e.RegistroRefeicao).WithMany(e => e.AnalisesImagem).HasForeignKey(e => e.RegistroRefeicaoId).OnDelete(DeleteBehavior.NoAction);
            });
        }

        private static void ConfigureNutricao(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AlimentoTermoBusca>(entity =>
            {
                entity.ToTable("AlimentoTermoBusca");
                entity.HasKey(e => new { e.AlimentoId, e.Tipo, e.Termo });
                entity.Property(e => e.Termo).HasMaxLength(64).IsUnicode(false).IsRequired();
                entity.HasIndex(e => new { e.Termo, e.Tipo, e.AlimentoId });
                entity.HasCheckConstraint("CK_AlimentoTermoBusca_Tipo", "[Tipo] IN (1,2,3)");
                entity.HasOne(e => e.Alimento).WithMany().HasForeignKey(e => e.AlimentoId).OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<Fonte>(entity =>
            {
                entity.ToTable("Fonte");
                entity.Property(e => e.Codigo).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Nome).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Descricao).HasMaxLength(1000);
                entity.Property(e => e.UrlBase).HasMaxLength(2048);
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.CriadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => e.Codigo).IsUnique();
            });

            modelBuilder.Entity<ImportacaoLote>(entity =>
            {
                entity.ToTable("ImportacaoLote");
                entity.Property(e => e.ArquivoNome).HasMaxLength(260).IsRequired();
                entity.Property(e => e.ArquivoHash).HasMaxLength(128).IsRequired();
                entity.Property(e => e.FormatoArquivo).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Status).HasDefaultValue(StatusImportacaoLote.Pendente);
                entity.Property(e => e.IniciadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.FinalizadoEm).HasPrecision(0);
                entity.Property(e => e.Observacoes).HasMaxLength(1000);
                entity.HasIndex(e => new { e.FonteId, e.ArquivoHash }).IsUnique();
                entity.HasIndex(e => new { e.FonteId, e.IniciadoEm });
                entity.HasCheckConstraint("CK_ImportacaoLote_FormatoArquivo", "[FormatoArquivo] IN ('JSONL','XLSX','CSV')");
                entity.HasCheckConstraint("CK_ImportacaoLote_Status", "[Status] IN (1,2,3,4,5)");
                entity.HasCheckConstraint("CK_ImportacaoLote_Contadores", "[TotalRegistros] >= 0 AND [RegistrosCriados] >= 0 AND [RegistrosAtualizados] >= 0 AND [RegistrosIgnorados] >= 0 AND [RegistrosComErro] >= 0");
                entity.HasOne(e => e.Fonte).WithMany(e => e.ImportacoesLote).HasForeignKey(e => e.FonteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.ImportadoPorUsuario).WithMany(e => e.ImportacoesLote).HasForeignKey(e => e.ImportadoPorUsuarioId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Nutriente>(entity =>
            {
                entity.ToTable("Nutriente");
                entity.Property(e => e.Codigo).HasMaxLength(64).IsRequired();
                entity.Property(e => e.Nome).HasMaxLength(255).IsRequired();
                entity.Property(e => e.UnidadePadrao).HasMaxLength(32).IsRequired();
                entity.Property(e => e.Grupo).HasMaxLength(128);
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.CriadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => e.Codigo).IsUnique();
            });

            modelBuilder.Entity<Alimento>(entity =>
            {
                entity.ToTable("Alimento");
                entity.Property(e => e.Nome).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Descricao).HasMaxLength(1000);
                entity.Property(e => e.Categoria).HasMaxLength(255);
                entity.Property(e => e.Marca).HasMaxLength(255);
                entity.Property(e => e.CodigoBarras).HasMaxLength(64);
                entity.Property(e => e.VersaoIndiceBusca).HasDefaultValue(0);
                entity.HasIndex(e => new { e.VersaoIndiceBusca, e.Id });
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.CriadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.AtualizadoEm).HasPrecision(0);
                entity.HasIndex(e => e.CodigoBarras).IsUnique().HasFilter("[CodigoBarras] IS NOT NULL");
                entity.HasIndex(e => e.Nome);
            });

            modelBuilder.Entity<AlimentoFonte>(entity =>
            {
                entity.ToTable("AlimentoFonte");
                entity.Property(e => e.CodigoExterno).HasMaxLength(128).IsRequired();
                entity.Property(e => e.UrlOrigem).HasMaxLength(2048);
                entity.Property(e => e.NomeOriginal).HasMaxLength(255);
                entity.Property(e => e.GrupoOriginal).HasMaxLength(255);
                entity.Property(e => e.TipoAlimentoOriginal).HasMaxLength(255);
                entity.Property(e => e.NomeCientificoOriginal).HasMaxLength(255);
                entity.Property(e => e.TextoLista).HasMaxLength(255);
                entity.Property(e => e.PayloadBruto).IsRequired();
                entity.Property(e => e.HashOrigem).HasMaxLength(128).IsRequired();
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.ImportadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => new { e.FonteId, e.CodigoExterno }).IsUnique();
                entity.HasIndex(e => new { e.FonteId, e.HashOrigem }).IsUnique();
                entity.HasIndex(e => e.AlimentoId).IncludeProperties(e => new { e.FonteId, e.Ativo, e.CodigoExterno });
                entity.HasCheckConstraint("CK_AlimentoFonte_PayloadBruto", "ISJSON([PayloadBruto]) = 1");
                entity.HasOne(e => e.Alimento).WithMany(e => e.AlimentosFonte).HasForeignKey(e => e.AlimentoId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Fonte).WithMany(e => e.AlimentosFonte).HasForeignKey(e => e.FonteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.ImportacaoLote).WithMany(e => e.AlimentosFonte).HasForeignKey(e => e.ImportacaoLoteId).OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<NutrienteFonte>(entity =>
            {
                entity.ToTable("NutrienteFonte");
                entity.Property(e => e.CodigoExterno).HasMaxLength(128).IsRequired();
                entity.Property(e => e.NomeOriginal).HasMaxLength(255).IsRequired();
                entity.Property(e => e.UnidadeOrigem).HasMaxLength(32).IsRequired();
                entity.Property(e => e.GrupoOriginal).HasMaxLength(128);
                entity.Property(e => e.PayloadBruto).IsRequired();
                entity.Property(e => e.HashOrigem).HasMaxLength(128).IsRequired();
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.ImportadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => new { e.FonteId, e.CodigoExterno }).IsUnique();
                entity.HasIndex(e => new { e.FonteId, e.HashOrigem }).IsUnique();
                entity.HasIndex(e => e.NutrienteId);
                entity.HasCheckConstraint("CK_NutrienteFonte_PayloadBruto", "ISJSON([PayloadBruto]) = 1");
                entity.HasOne(e => e.Nutriente).WithMany(e => e.NutrientesFonte).HasForeignKey(e => e.NutrienteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Fonte).WithMany(e => e.NutrientesFonte).HasForeignKey(e => e.FonteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.ImportacaoLote).WithMany(e => e.NutrientesFonte).HasForeignKey(e => e.ImportacaoLoteId).OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<AlimentoNutrienteFonte>(entity =>
            {
                entity.ToTable("AlimentoNutrienteFonte");
                entity.Property(e => e.ValorOriginal).HasMaxLength(64).IsRequired();
                entity.Property(e => e.ValorNumerico).HasPrecision(18, 6);
                entity.Property(e => e.BaseQuantidade).HasPrecision(18, 6).HasDefaultValue(100m);
                entity.Property(e => e.BaseUnidade).HasMaxLength(32).HasDefaultValue("g").IsRequired();
                entity.Property(e => e.ReferenciaDescricao).HasMaxLength(255);
                entity.Property(e => e.QuantidadePor100g).HasPrecision(18, 6);
                entity.Property(e => e.QuantidadePorPorcao).HasPrecision(18, 6);
                entity.Property(e => e.ImportadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.HasIndex(e => new { e.AlimentoFonteId, e.NutrienteFonteId }).IsUnique();
                entity.HasIndex(e => e.ImportacaoLoteId);
                entity.HasCheckConstraint("CK_AlimentoNutrienteFonte_PayloadBruto", "[PayloadBruto] IS NULL OR ISJSON([PayloadBruto]) = 1");
                entity.HasCheckConstraint("CK_AlimentoNutrienteFonte_ValorNumerico", "[ValorNumerico] IS NULL OR [ValorNumerico] >= 0");
                entity.HasCheckConstraint("CK_AlimentoNutrienteFonte_BaseQuantidade", "[BaseQuantidade] > 0");
                entity.HasCheckConstraint("CK_AlimentoNutrienteFonte_QuantidadePor100g", "[QuantidadePor100g] IS NULL OR [QuantidadePor100g] >= 0");
                entity.HasCheckConstraint("CK_AlimentoNutrienteFonte_QuantidadePorPorcao", "[QuantidadePorPorcao] IS NULL OR [QuantidadePorPorcao] >= 0");
                entity.HasOne(e => e.AlimentoFonte).WithMany(e => e.AlimentosNutrientesFonte).HasForeignKey(e => e.AlimentoFonteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.NutrienteFonte).WithMany(e => e.AlimentosNutrientesFonte).HasForeignKey(e => e.NutrienteFonteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.ImportacaoLote).WithMany(e => e.AlimentosNutrientesFonte).HasForeignKey(e => e.ImportacaoLoteId).OnDelete(DeleteBehavior.NoAction);
            });

            modelBuilder.Entity<AlimentoNutriente>(entity =>
            {
                entity.ToTable("AlimentoNutriente");
                entity.Property(e => e.QuantidadePor100g).HasPrecision(18, 6);
                entity.Property(e => e.QuantidadePorPorcao).HasPrecision(18, 6);
                entity.Property(e => e.PorcaoDescricao).HasMaxLength(128);
                entity.Property(e => e.AtualizadoEm).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.Property(e => e.Observacoes).HasMaxLength(512);
                entity.HasIndex(e => new { e.AlimentoId, e.NutrienteId }).IsUnique()
                    .IncludeProperties(e => new { e.Ativo, e.FontePrincipalId, e.AlimentoFonteId, e.NutrienteFonteId, e.QuantidadePor100g, e.PossuiTrace });
                entity.HasIndex(e => e.FontePrincipalId);
                entity.HasCheckConstraint("CK_AlimentoNutriente_QuantidadePor100g", "[QuantidadePor100g] IS NULL OR [QuantidadePor100g] >= 0");
                entity.HasCheckConstraint("CK_AlimentoNutriente_QuantidadePorPorcao", "[QuantidadePorPorcao] IS NULL OR [QuantidadePorPorcao] >= 0");
                entity.HasCheckConstraint("CK_AlimentoNutriente_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                entity.HasOne(e => e.Alimento).WithMany(e => e.AlimentosNutrientes).HasForeignKey(e => e.AlimentoId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Nutriente).WithMany(e => e.AlimentosNutrientes).HasForeignKey(e => e.NutrienteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.FontePrincipal).WithMany(e => e.AlimentosNutrientesPrincipais).HasForeignKey(e => e.FontePrincipalId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.ImportacaoLote).WithMany(e => e.AlimentosNutrientes).HasForeignKey(e => e.ImportacaoLoteId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.AlimentoFonte).WithMany(e => e.AlimentosNutrientes).HasForeignKey(e => e.AlimentoFonteId).OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.NutrienteFonte).WithMany(e => e.AlimentosNutrientes).HasForeignKey(e => e.NutrienteFonteId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<CacheNutricional>(entity =>
            {
                entity.ToTable("CacheNutricional");
                entity.Property(e => e.ChaveBusca).HasMaxLength(512).IsRequired();
                entity.Property(e => e.CodigoOrigem).HasMaxLength(128);
                entity.Property(e => e.UrlOrigem).HasMaxLength(2048);
                entity.Property(e => e.ResultadoJson).IsRequired();
                entity.Property(e => e.DataConsulta).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
                entity.Property(e => e.DataExpiracao).HasPrecision(0);
                entity.Property(e => e.Ativo).HasDefaultValue(true);
                entity.HasIndex(e => new { e.FonteId, e.ChaveBusca }).IsUnique();
                entity.HasIndex(e => e.AlimentoId);
                entity.HasCheckConstraint("CK_CacheNutricional_NivelConfianca", "[NivelConfianca] IS NULL OR ([NivelConfianca] >= 0 AND [NivelConfianca] <= 1)");
                entity.HasCheckConstraint("CK_CacheNutricional_PayloadBruto", "[PayloadBruto] IS NULL OR ISJSON([PayloadBruto]) = 1");
                entity.HasCheckConstraint("CK_CacheNutricional_ResultadoJson", "ISJSON([ResultadoJson]) = 1");
                entity.HasOne(e => e.Fonte).WithMany(e => e.CachesNutricionais).HasForeignKey(e => e.FonteId).OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Alimento).WithMany(e => e.CachesNutricionais).HasForeignKey(e => e.AlimentoId).OnDelete(DeleteBehavior.SetNull);
            });
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}

#pragma warning restore CS0618
