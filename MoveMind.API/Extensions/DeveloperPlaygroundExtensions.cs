using Microsoft.Extensions.FileProviders;

namespace MoveMind.API.Extensions
{
    public static class DeveloperPlaygroundExtensions
    {
        public static void UseDeveloperPlayground(this WebApplication app)
        {
            if (!app.Configuration.GetValue<bool>("DeveloperDashboard:Enabled"))
                return;

            var arquivos = new PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "wwwroot", "dev"));
            app.Lifetime.ApplicationStopped.Register(arquivos.Dispose);

            // Mapear somente esta pasta impede acesso aos assets quando a flag estiver desligada.
            app.Map("/dev", playground =>
            {
                playground.Use(async (context, next) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                    context.Response.Headers["Referrer-Policy"] = "no-referrer";
                    context.Response.Headers["Content-Security-Policy"] =
                        "default-src 'self'; script-src 'self'; style-src 'self'; font-src 'self'; " +
                        "img-src 'self' blob: https:; connect-src 'self'; object-src 'none'; " +
                        "base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
                    await next();
                });
                playground.UseDefaultFiles(new DefaultFilesOptions { FileProvider = arquivos });
                playground.UseStaticFiles(new StaticFileOptions { FileProvider = arquivos });
                playground.Run(context =>
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return Task.CompletedTask;
                });
            });
        }
    }
}
