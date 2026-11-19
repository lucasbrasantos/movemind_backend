using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Entities.Identity;

namespace MoveMind.DAO.Data;

public partial class ApplicationDbContext
{
    public DbSet<DesafioAutenticacao> DesafiosAutenticacao => Set<DesafioAutenticacao>();

    private static void ConfigureAuth(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationUser>().HasIndex(x => x.NormalizedEmail)
            .HasDatabaseName("EmailIndex").IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        modelBuilder.Entity<ApplicationUser>().Property(x => x.VersaoSessao).HasDefaultValue(0);
        modelBuilder.Entity<DesafioAutenticacao>(entity =>
        {
            entity.ToTable("DesafioAutenticacao");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Finalidade).HasMaxLength(32).IsRequired();
            entity.Property(x => x.CodigoHash).HasMaxLength(512).IsRequired();
            entity.Property(x => x.Versao).IsRowVersion();
            entity.HasIndex(x => new { x.AspNetUserId, x.CriadoEm });
            entity.HasOne(x => x.AspNetUser).WithMany().HasForeignKey(x => x.AspNetUserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
