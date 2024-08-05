using Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public sealed class LoginController : ControllerBase
    {
        public const string CookieKey = "access_token";

        private readonly DiscordService _discordService;

        public LoginController(DiscordService discordService)
        {
            _discordService = discordService;
        }

        [HttpGet(DiscordService.CallbackPath)]
        public async Task<IActionResult> CallbackHandler()
        {
            if (!Request.Query.TryGetValue("code", out var codeValue))
            {
                return NotFound();
            }

            var code = codeValue.ToString();

            if (code == string.Empty)
            {
                return NotFound();
            }

            var (success, tokenObj) = await _discordService.ExchangeCodeForAccessToken(code);

            if (success)
            {
                var cookieValue = tokenObj["access_token"].ToString();
                var expiresIn = tokenObj["expires_in"].GetValue<int>();

                return SetCookieAndRedirect(cookieValue, expiresIn);
            }

            return BadRequest(tokenObj);
        }

        private IActionResult SetCookieAndRedirect(string value, int seconds)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                Expires = DateTimeOffset.UtcNow.AddSeconds(seconds),
            };

            Response.Cookies.Append(CookieKey, value, cookieOptions);

            return Redirect("/");
        }
    }
}
