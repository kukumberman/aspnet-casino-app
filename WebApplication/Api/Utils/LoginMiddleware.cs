using Api.Services;

namespace Api.Utils
{
    public sealed class LoginMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly DiscordService _discordService;

        public LoginMiddleware(RequestDelegate next, DiscordService discordService)
        {
            _next = next;
            _discordService = discordService;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var query = context.Request.QueryString;

            if (query.HasValue && query.Value.Equals("?login"))
            {
                var url = _discordService.GetAuthUrl();
                context.Response.Redirect(url);
                return;
            }

            await _next(context);
        }
    }

    public static class LoginMiddlewareExtensions
    {
        public static IApplicationBuilder UseLoginMiddleware(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<LoginMiddleware>();
        }
    }
}
