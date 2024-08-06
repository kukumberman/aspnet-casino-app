using Api.Controllers;
using Api.Models;
using Api.Services;
using Api.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System.Net.WebSockets;

namespace Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddHostedService<MyStartupHostedService>();

            // Add services to the container.
            SetupStaticItems(builder);

            builder.Services.AddDbContext<CasinoDbContext>(options =>
            {
                var connectionString = builder.Configuration.GetConnectionString("SqlServer");
                options.UseSqlServer(connectionString);
            });

            var jwtSigningKey = builder.Configuration.GetValue<string>(
                "AppPrivateConfig:Jwt:SigningKey"
            );
            var tokenService = new TokenService(jwtSigningKey);

            builder.Services.AddSingleton<DiscordService>();
            builder.Services.AddSingleton(tokenService);

            builder.Services
                .AddAuthentication(options =>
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
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseWebSockets();
            app.UseHttpsRedirection();

            ConfigureStaticFiles(builder, app);
            app.UseAuthorization();

            app.MapControllers();

            WebSocketController.OnConnectionOpen += WebSocketController_OnConnectionOpen;
            WebSocketController.OnConnectionClosed += WebSocketController_OnConnectionClosed;
            WebSocketController.OnMessage += WebSocketController_OnMessage;

            app.Run();
        }

        private static void ConfigureStaticFiles(WebApplicationBuilder builder, WebApplication app)
        {
            var baseUrl = Path.Combine(
                builder.Environment.WebRootPath,
                "yuriyklepikov-csgodouble-master"
            );
            var fileProvider = new PhysicalFileProvider(baseUrl);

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

        private static void WebSocketController_OnConnectionOpen(WebSocket socket)
        {
            Console.WriteLine(WebSocketController.Connections.Count);
        }

        private static void WebSocketController_OnConnectionClosed(WebSocket socket)
        {
            Console.WriteLine(WebSocketController.Connections.Count);
        }

        private static void WebSocketController_OnMessage(WebSocket socket, string message)
        {
            Console.WriteLine(message);
        }
    }
}
