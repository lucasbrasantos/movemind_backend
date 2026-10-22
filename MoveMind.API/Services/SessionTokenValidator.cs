using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using System.Security.Claims;

namespace MoveMind.API.Services;

public class SessionTokenValidator(ApplicationDbContext context)
{
    public async Task<bool> ValidarAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var value = principal.FindFirstValue("session_version");
        // Tokens emitidos antes da migração correspondem à versão inicial.
        var versao = 0;
        if (value is not null && (!int.TryParse(value, out versao) || versao < 0)) return false;
        return id is not null && await context.Users.AsNoTracking().AnyAsync(x => x.Id == id &&
            x.VersaoSessao == versao && x.Usuario != null && x.Usuario.Ativo, cancellationToken);
    }
}
