using Microsoft.Extensions.FileProviders;
using Serilog;
using TiendaCry.Backend.Manejadores;
using TiendaCry.Backend.Implementacion;
using TiendaCry.Backend.Repositories;
using TiendaCry.Backend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using TiendaCry.Backend.Options;
using Microsoft.EntityFrameworkCore;
using TiendaCry.Backend.Data;
using TiendaCry.Backend.Data.Seeder;

namespace TiendaCry.Backend
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddSerilog((services, configuration) =>
            {
                configuration.ReadFrom.Configuration(builder.Configuration);
            });

            builder.Services.AddExceptionHandler<ManejadorExcepciones>();
            builder.Services.AddProblemDetails();

            builder.Services.AddSingleton<ITokenService, TokenService>();
            builder.Services.AddScoped<IUsuarioRepository, UsuarioRepositoryPsqlEF>();
            builder.Services.AddScoped<IRegisterRepository, RegisterRepositoryPsqlEF>();
            builder.Services.AddScoped<ISesionUsuarioRepository, SesionUsuarioRepositoryPsqlEF>();
            builder.Services.AddScoped<LoginService>();
            builder.Services.AddScoped<SesionService>();
            builder.Services.AddScoped<RegisterService>();
            builder.Services.AddScoped<UsuarioService>();
            builder.Services.AddScoped<PerfilService>();
            builder.Services.AddScoped<ISocioRepository, SocioRepositoryPsqlEF>();
            builder.Services.AddScoped<SocioService>();
            builder.Services.AddScoped<IPagoMembresiaRepository, PagoMembresiaRepositoryPsqlEF>();
            builder.Services.AddScoped<PagoMembresiaService>();
            builder.Services.AddScoped<MercadoPagoWebhookService>();
            builder.Services.AddScoped<ITiendaRepository, TiendaRepositoryPsqlEF>();
            builder.Services.AddScoped<IEmpleadoRepository, EmpleadoRepositoryPsqlEF>();
            builder.Services.AddScoped<EmpleadoService>();
            builder.Services.AddScoped<TiendaService>();
            builder.Services.AddScoped<IPromocionRepository, PromocionRepositoryPsqlEF>();
            builder.Services.AddScoped<IImagenRepository, ImagenRepositoryPsqlEF>();
            builder.Services.AddScoped<PromocionService>();
            builder.Services.AddScoped<ImagenService>();
            builder.Services.AddScoped<IProvinciaRepository, ProvinciaRepositoryPsqlEF>();
            builder.Services.AddScoped<ProvinciaService>();
            builder.Services.AddScoped<ICategoriaRepository, CategoriaRepositoryPsqlEF>();
            builder.Services.AddScoped<CategoriaService>();
            builder.Services.AddScoped<EmailService>();
            builder.Services.AddScoped<ITokenEmailRepository, TokenEmailRepositoryPsqlEF>();
            builder.Services.AddScoped<VerificacionEmailService>();
            builder.Services.AddScoped<RecuperacionContrasenaService>();

            builder.Services.AddOptions<EmailSettings>()
                .BindConfiguration("EmailSettings");

            builder.Services.AddOptions<JwtSettings>()
                .BindConfiguration("JwtSettings");

            builder.Services.AddOptions<MercadoPagoSettings>()
                .BindConfiguration("MercadoPago");

            builder.Services.AddOptions<TiendaNubeSettings>()
                .BindConfiguration("TiendaNube");


            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer();

            builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
                .Configure<IOptions<JwtSettings>>((options, jwtSettingsOptions) =>
                {
                    var jwtSettings = jwtSettingsOptions.Value;

                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
                        RoleClaimType = ClaimTypes.Role,
                        ClockSkew = TimeSpan.Zero
                    };
                });

            // Add services to the container.
            builder.Services.AddDbContext<DataContext>(options => 
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            // Recordar que le permití que redireccione porque la API me llevaba a otro lado.

            builder.Services.AddHttpClient("TiendaNube", client =>
            {
                client.BaseAddress = new Uri("https://api.tiendanube.com/2026-11/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            builder.Services.AddScoped<TiendaNubeCuponService>();
            builder.Services.AddScoped<CuponService>();
            builder.Services.AddScoped<ICuponRepository, CuponRepositoryPsqlEF>();
            builder.Services.AddScoped<ITokenQrRepository, TokenQrRepositoryPsqlEF>();

            builder.Services.AddHttpClient("Georef", client =>
            {
                client.BaseAddress =
                    new Uri("https://apis.datos.gob.ar/georef/api/v2.0/");
            }).ConfigurePrimaryHttpMessageHandler(() =>
            new HttpClientHandler
            {
                AllowAutoRedirect = true
            });
            
            builder.Services.AddHttpClient("MercadoPago", client =>
            {
                client.BaseAddress = new Uri("https://api.mercadopago.com/");
                client.Timeout = TimeSpan.FromSeconds(15);
            });
            
            builder.Services.AddCors(options =>
            {
                if (builder.Environment.IsProduction())
                {
                    options.AddPolicy("Web", policy =>
                    {
                        policy.WithOrigins("https://tiendacry.runasp.net")
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                    });
                }
                else if (builder.Environment.IsDevelopment())
                {
                    options.AddPolicy("Web", policy =>
                    {
                        policy.WithOrigins("https://localhost:7264")
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                    });
                }
            });

            builder.Services.AddScoped<SeederEstados>();
            builder.Services.AddScoped<SeederRolesTienda>();
            builder.Services.AddScoped<SeederCategorias>();
            builder.Services.AddScoped<SeederTiposTokenEmail>();
            builder.Services.AddScoped<SeederUbicacion>();

            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var seederEstados = scope.ServiceProvider
                    .GetRequiredService<SeederEstados>();

                await seederEstados.SeedAsync();

                SeederRolesTienda seederRolesTienda = scope.ServiceProvider.GetRequiredService<SeederRolesTienda>();

                await seederRolesTienda.SeedAsync();

                SeederCategorias seederCategorias = scope.ServiceProvider.GetRequiredService<SeederCategorias>();

                await seederCategorias.SeedAsync();

                var seederTiposTokenEmail = scope.ServiceProvider
                    .GetRequiredService<SeederTiposTokenEmail>();

                await seederTiposTokenEmail.SeedAsync();

                var seederUbicacion = scope.ServiceProvider
                    .GetRequiredService<SeederUbicacion>();

                await seederUbicacion.SeedAsync();
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseExceptionHandler();

            app.UseHttpsRedirection();

            app.UseCors("Web");

            string webRoot = app.Environment.WebRootPath
                ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");

            string carpetaImagenes = Path.Combine(webRoot, "uploads", "promociones");

            Directory.CreateDirectory(carpetaImagenes);

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(carpetaImagenes),
                RequestPath = "/uploads/promociones"
            });

            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
