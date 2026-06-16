using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Models.API;

namespace MoveMind.API.Util
{
    public static class IdentitySeeder
    {
        public const string AdminRole = "Admin";
        public const string UsuarioRole = "Usuario";

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var options = scope.ServiceProvider.GetRequiredService<IOptions<SeedAdminOptions>>().Value;

            await EnsureRoleAsync(roleManager, AdminRole);
            await EnsureRoleAsync(roleManager, UsuarioRole);

            if (string.IsNullOrWhiteSpace(options.Email) ||
                string.IsNullOrWhiteSpace(options.Password) ||
                string.IsNullOrWhiteSpace(options.NomeCompleto))
            {
                return;
            }

            var admin = await userManager.FindByEmailAsync(options.Email);

            if (admin is null)
            {
                await using var transaction = await context.Database.BeginTransactionAsync();

                admin = new ApplicationUser
                {
                    UserName = options.Email,
                    Email = options.Email,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(admin, options.Password);

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(string.Join(" ", createResult.Errors.Select(e => e.Description)));
                }

                context.Usuarios.Add(new Usuario
                {
                    AspNetUserId = admin.Id,
                    NomeCompleto = options.NomeCompleto,
                    Ativo = true,
                    DataCadastro = DateTime.UtcNow
                });

                await context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            else
            {
                var hasUsuario = await context.Usuarios.AnyAsync(e => e.AspNetUserId == admin.Id);

                if (!hasUsuario)
                {
                    context.Usuarios.Add(new Usuario
                    {
                        AspNetUserId = admin.Id,
                        NomeCompleto = options.NomeCompleto,
                        Ativo = true,
                        DataCadastro = DateTime.UtcNow
                    });

                    await context.SaveChangesAsync();
                }
            }

            if (!await userManager.IsInRoleAsync(admin, AdminRole))
            {
                await userManager.AddToRoleAsync(admin, AdminRole);
            }
        }

        private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string roleName)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
