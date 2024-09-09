using System.Net.WebSockets;
using Api.Controllers;
using Api.Database;
using Api.Middleware;
using Api.Models;
using Api.Repositories;
using Api.Services;
using Api.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddHostedService<MyStartupHostedService>();
            builder.Services.AddHostedService<MyBackgroundService>();

            // Add services to the container.
            SetupStaticItems(builder);

#pragma warning disable ASP0013
            builder.WebHost.ConfigureAppConfiguration(
                (hostingContext, config) =>
                {
                    var isRender = Environment.GetEnvironmentVariable("RENDER") == "true";
                    var isContainer =
                        Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";

                    if (isRender)
                    {
                        config.AddJsonFile("/etc/secrets/appsettings.Render.json");
                    }
                    else if (isContainer)
                    {
                        config.AddJsonFile("./appsettings.Docker.json");
                    }
                }
            );
#pragma warning restore ASP0013

            builder.Services.AddDbContext<CasinoDbContext>(options =>
            {
                var key = builder.Configuration.GetValue<string>("ConnectionStringKey");

                var connectionString = builder.Configuration.GetConnectionString(key);

                var migrationAssemblyname = string.Format("Api.Migrations.{0}", key);

                if (key == "SqlServer")
                {
                    options.UseSqlServer(
                        connectionString,
                        x => x.MigrationsAssembly(migrationAssemblyname)
                    );
                }
                else if (key == "Npgsql")
                {
                    options.UseNpgsql(
                        connectionString,
                        x => x.MigrationsAssembly(migrationAssemblyname)
                    );
                }
            });

            var jwtSigningKey = builder.Configuration.GetValue<string>(
                "AppPrivateConfig:Jwt:SigningKey"
            );
            var tokenService = new TokenService(jwtSigningKey);

            var appPrivateConfig = new AppPrivateConfig();
            builder.Configuration.Bind("AppPrivateConfig", appPrivateConfig);

            builder.Services.AddSingleton(appPrivateConfig);
            builder.Services.AddSingleton<DiscordService>();
            builder.Services.AddSingleton(tokenService);
            builder.Services.AddSingleton<RouletteService>();
            builder.Services.AddTransient<UserCustomMiddleware>();
            builder.Services.AddTransient<BalanceTransferService>();
            builder.Services.AddTransient<PromocodeService>();

            builder.Services.AddScoped<RoleRepository>();

            builder
                .Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = tokenService.GetTokenValidationParameters();
                });

            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(SetupSwaggerGenOptions);

            var baseUrl = Path.Combine(
                builder.Environment.WebRootPath,
                "yuriyklepikov-csgodouble-master"
            );
            builder.Services.AddSingleton(new PhysicalFileProvider(baseUrl));

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();
                dbContext.Database.Migrate();
            }

            // Configure the HTTP request pipeline.
            if (
                app.Environment.IsDevelopment()
                || app.Configuration.GetValue<bool>("UseSwaggerInProduction")
            )
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseWebSockets();
            app.UseHttpsRedirection();

            ConfigureStaticFiles(builder, app);
            app.UseAuthorization();

            app.MapControllers();

            WebSocketController.OnMessage += WebSocketController_OnMessage;

            app.Run();
        }

        private static void SetupSwaggerGenOptions(SwaggerGenOptions options)
        {
            options.AddSecurityDefinition(
                "Bearer",
                new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Please enter a valid token",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "Bearer"
                }
            );

            options.AddSecurityRequirement(
                new OpenApiSecurityRequirement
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
                        new string[] { }
                    }
                }
            );
        }

        private static void ConfigureStaticFiles(WebApplicationBuilder builder, WebApplication app)
        {
            var fileProvider = app.Services.GetRequiredService<PhysicalFileProvider>();

            app.UseLoginMiddleware();

            app.UseDefaultFiles(
                new DefaultFilesOptions
                {
                    FileProvider = fileProvider,
                    DefaultFileNames = new List<string> { "index.php" },
                }
            );
            app.UseStaticFiles(
                new StaticFileOptions
                {
                    FileProvider = fileProvider,
                    ContentTypeProvider = new CustomContentTypeProvider(),
                }
            );
        }

        private static void SetupStaticItems(WebApplicationBuilder builder)
        {
            var path = Path.Combine(builder.Environment.ContentRootPath, "items.json");
            var json = File.ReadAllText(path);

            var items = JsonUtility.Deserialize<StaticItem[]>(json);

            var storage = new StaticItemStorage { Items = items };
            builder.Services.AddSingleton(storage);
        }

        private static void WebSocketController_OnMessage(WebSocket socket, string message)
        {
            //Console.WriteLine(message);
        }
    }
}
