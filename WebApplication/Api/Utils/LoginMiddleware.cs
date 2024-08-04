namespace Api.Utils
{
    public sealed class LoginMiddleware
    {
        private readonly RequestDelegate _next;

        public LoginMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var query = context.Request.QueryString;

            if (query.HasValue && query.Value.Equals("?login"))
            {
                // todo: redirect to discord url instead
                context.Response.Redirect("https://www.google.com/");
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
