using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MoveMind.API.Extensions;
using MoveMind.API.Middleware;
using MoveMind.API.Util;
using MoveMind.API.Workers;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IRepository;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Repository;
using MoveMind.DAO.Service;
using MoveMind.Util.Responses;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;
using System.Text;
using MoveMind.API.Services;

namespace MoveMind.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var config = builder.Configuration;
            var env = builder.Environment;
            var connectionString = config.GetConnectionString(env.EnvironmentName)
                ?? throw new InvalidOperationException($"Connection string '{env.EnvironmentName}' nao configurada.");

            builder.Host.UseSerilog((context, services, loggerConfiguration) =>
            {
                loggerConfiguration
                    .MinimumLevel.Information()
                    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                    .Enrich.FromLogContext()
                    .WriteTo.Console()
                    .WriteTo.MSSqlServer(connectionString, new MSSqlServerSinkOptions
                    {
                        TableName = "Log",
                        AutoCreateSqlTable = false
                    });
            });

            builder.Services.Configure<JwtOptions>(config.GetSection("Jwt"));
            builder.Services.Configure<SmtpOptions>(config.GetSection("Smtp"));
            builder.Services.Configure<FirebaseAdminOptions>(config.GetSection("FirebaseAdmin"));
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IVerificadorIdentidadeGoogle, FirebaseGoogleVerifier>();
            builder.Services.AddSingleton<IEnvioPush, FirebasePushSender>();
            builder.Services.AddScoped<PushService>();
            builder.Services.AddScoped<LembreteService>();
            builder.Services.AddScoped<MedicamentoService>();
            builder.Services.AddScoped<LembreteDisparador>();
            builder.Services.AddHostedService<LembreteWorker>();
            builder.Services.AddScoped<IEmailAutenticacao, SmtpEmailAutenticacao>();
            builder.Services.AddScoped<SessionTokenValidator>();
            builder.Services.AddRateLimiter(AuthRateLimiting.Configure);
            builder.Services.Configure<SeedAdminOptions>(config.GetSection("SeedAdmin"));
            builder.Services.Configure<GeminiOptions>(config.GetSection("Gemini"));
            builder.Services.Configure<SupabaseOptions>(config.GetSection("Supabase"));
            builder.Services.Configure<SeedNutricionalOptions>(builder.Configuration.GetSection("SeedNutricional"));
            builder.Services.Configure<AnaliseRefeicaoOptions>(config.GetSection("AnaliseRefeicao"));

            var jwtOptions = config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key));

            builder.Services.AddControllers();
            builder.Services.Configure<ApiBehaviorOptions>(options =>
            {
                var respostaPadrao = options.InvalidModelStateResponseFactory;
                options.InvalidModelStateResponseFactory = context =>
                {
                    var path = context.HttpContext.Request.Path;
                    if (!path.StartsWithSegments("/api/v1"))
                        return respostaPadrao(context);
                    context.HttpContext.Items[RequestDiagnosticsMiddleware.ErrorCodeItem] = "validation_failed";
                    return new BadRequestObjectResult(new ResponseObject<object>
                    {
                        IsRequestSuccessful = false, Code = "validation_failed", ErrorMessage = "Dados inválidos. Confira os campos obrigatórios e tente novamente."
                    });
                };
            });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "MoveMind API", Version = "v1" });
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header
                });
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services
                .AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.User.RequireUniqueEmail = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateIssuerSigningKey = true,
                        ValidateLifetime = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidAudience = jwtOptions.Audience,
                        IssuerSigningKey = signingKey,
                        ClockSkew = TimeSpan.FromMinutes(2)
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = async context =>
                        {
                            var validator = context.HttpContext.RequestServices.GetRequiredService<SessionTokenValidator>();
                            if (!await validator.ValidarAsync(context.Principal!, context.HttpContext.RequestAborted))
                                context.Fail("Sessão inválida ou revogada.");
                        }
                    };
                });

            builder.Services.AddAuthorization();
            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            builder.Services.AddScoped(typeof(IService<>), typeof(Service<>));
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<IUsuarioService, UsuarioService>();
            builder.Services.AddScoped<IPerfilSaudeService, PerfilSaudeService>();
            builder.Services.AddScoped<IMetaHabitoService, MetaHabitoService>();
            builder.Services.AddScoped<IMetaAlimentacaoService, MetaAlimentacaoService>();
            builder.Services.AddScoped<ISugestaoMetaAlimentacaoService, SugestaoMetaAlimentacaoService>();
            builder.Services.AddScoped<IPrioridadesService, PrioridadesService>();
            builder.Services.AddScoped<IRegistroAguaService, RegistroAguaService>();
            builder.Services.AddScoped<IRegistroSonoService, RegistroSonoService>();
            builder.Services.AddScoped<IInsightsService, InsightsService>();
            builder.Services.AddScoped<IAlimentoService, AlimentoService>();
            builder.Services.AddScoped<NutricaoImportacaoService>();
            builder.Services.AddScoped<AlimentoIndiceBuscaService>();
            builder.Services.AddScoped<IRegistroRefeicaoService, RegistroRefeicaoService>();
            builder.Services.AddScoped<IAnaliseRefeicaoService, AnaliseRefeicaoService>();
            builder.Services.AddHttpClient<IImagemRefeicaoStorage, SupabaseImagemRefeicaoStorage>(client => client.Timeout = Timeout.InfiniteTimeSpan);
            builder.Services.AddHttpClient<IIdentificacaoImagemRefeicaoService, GeminiIdentificacaoImagemRefeicaoService>(client => client.Timeout = Timeout.InfiniteTimeSpan);
            builder.Services.AddHostedService<AnaliseRefeicaoWorker>();

            var app = builder.Build();

            await ApplyMigrationsAsync(app.Services);
            await IdentitySeeder.SeedAsync(app.Services);
            await NutricaoSeeder.SeedAsync(app.Services);
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AlimentoIndiceBuscaService>().InicializarAsync();
            }
            catch (Exception ex)
            {
                // Busca devolve indisponibilidade ate retomar o indice; registro manual continua acessivel.
                Log.Error("Indice nutricional nao concluido. Proximo startup retoma os lotes. Tipo {TipoFalha}", ex.GetType().Name);
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else app.UseHttpsRedirection();

            app.UseMiddleware<RequestDiagnosticsMiddleware>();
            app.UseMiddleware<ExceptionHandlingMiddleware>();
            app.UseMiddleware<ApiStatusErrorMiddleware>();
            app.UseDeveloperPlayground();
            app.UseRouting();
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.Run();
        }

        private static async Task ApplyMigrationsAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            await context.Database.MigrateAsync();
        }
    }
}
