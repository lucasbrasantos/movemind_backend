using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Entities.Saude;

namespace MoveMind.DAO.Data;

public partial class ApplicationDbContext
{
    public DbSet<ConfiguracaoMetaAlimentacao> ConfiguracoesMetaAlimentacao => Set<ConfiguracaoMetaAlimentacao>();
    public DbSet<MetaAlimentacao> MetasAlimentacao => Set<MetaAlimentacao>();

    private static void ConfigureMetasAlimentacao(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConfiguracaoMetaAlimentacao>(entity =>
        {
            entity.ToTable("ConfiguracaoMetaAlimentacao");
            entity.HasKey(e => e.UsuarioId);
            entity.Property(e => e.UsuarioId).ValueGeneratedNever();
            entity.Property(e => e.Versao).IsConcurrencyToken();
            entity.HasOne(e => e.Usuario).WithOne().HasForeignKey<ConfiguracaoMetaAlimentacao>(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<MetaAlimentacao>(entity =>
        {
            entity.ToTable("MetaAlimentacao", table =>
            {
                table.HasCheckConstraint("CK_MetaAlimentacao_Vigencia", "[Fim] IS NULL OR [Fim] >= [Inicio]");
                foreach (var campo in new[] { "CaloriasKcal", "ProteinasG", "CarboidratosDisponiveisG", "GordurasG" })
                    table.HasCheckConstraint($"CK_MetaAlimentacao_{campo}", $"[{campo}] IS NULL OR [{campo}] > 0");
            });
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Inicio).HasColumnType("date");
            entity.Property(e => e.Fim).HasColumnType("date");
            entity.Property(e => e.CaloriasKcal).HasPrecision(18, 2);
            entity.Property(e => e.ProteinasG).HasPrecision(18, 2);
            entity.Property(e => e.CarboidratosDisponiveisG).HasPrecision(18, 2);
            entity.Property(e => e.GordurasG).HasPrecision(18, 2);
            entity.HasIndex(e => new { e.UsuarioId, e.Inicio }).IsUnique();
            entity.HasOne(e => e.Configuracao).WithMany(e => e.Periodos).HasForeignKey(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
