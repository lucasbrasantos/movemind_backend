using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MoveMind.DAO.Data;

// Tooling EF nao inicializa a API, seus provedores externos ou o bootstrap.
// Para gerar o modelo nao ha conexao; a atualizacao usa uma conexao explicita.
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ??
            "Server=(localdb)\\mssqllocaldb;Database=movemind_temp1;Trusted_Connection=True;TrustServerCertificate=True";
        return new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
    }
}
