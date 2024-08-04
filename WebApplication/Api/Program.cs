using Api.Models;
using Api.Utils;
using Microsoft.Extensions.FileProviders;
using System.Text.Json;

namespace Api
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            SetupStaticItems(builder);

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

            app.UseHttpsRedirection();

            ConfigureStaticFiles(builder, app);
            app.UseAuthorization();

            app.MapControllers();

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

            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            var items = JsonSerializer.Deserialize<StaticItem[]>(json, options);

            var storage = new StaticItemStorage { Items = items };
            builder.Services.AddSingleton(storage);
        }
    }
}
