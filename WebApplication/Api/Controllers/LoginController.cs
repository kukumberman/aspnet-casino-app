using Api.Database;
using Api.Database.Models;
using Api.Models.Legacy;
using Api.Repositories;
using Api.Services;
using Api.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public sealed class LoginController : ControllerBase
    {
        public const string CookieKey = "access_token";

        private readonly DiscordService _discordService;
        private readonly CasinoDbContext _dbContext;
        private readonly TokenService _tokenService;
        private readonly RoleRepository _roleRepository;

        public LoginController(
            DiscordService discordService,
            CasinoDbContext dbContext,
            TokenService tokenService,
            RoleRepository roleRepository
        )
        {
            _discordService = discordService;
            _dbContext = dbContext;
            _tokenService = tokenService;
            _roleRepository = roleRepository;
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

            var tokenObj = await _discordService.ExchangeCodeForAccessToken(code);

            if (tokenObj == null)
            {
                return BadRequest();
            }

            var discordUser = await DiscordApi.GetUserFromToken(tokenObj.access_token);

            if (discordUser == null)
            {
                return Unauthorized();
            }

            var discordId = discordUser.id;

            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.DiscordId == discordId);

            if (user == null)
            {
                const string defaultAvatarId = "fef49e7fa7e1997310d705b2a6158ff8dc1cdfeb";

                user = new User
                {
                    Id = Ulid.NewUlid().ToString(),
                    DiscordId = discordId,
                    SteamID64 = null,
                    Name = discordUser.GetDisplayName(),
                    Balance = 0,
                    Avatar184 = string.Format("/80/{0}_full.jpg", defaultAvatarId),
                    Avatar32 = string.Format("/80/{0}.jpg", defaultAvatarId),
                    Rank = RankConstants.Default,
                    Promocode = null,
                };

                await _dbContext.Users.AddAsync(user);

                await _dbContext.SaveChangesAsync();

                await _roleRepository.AssignDefaultRoleAsync(user);
            }

            var expiresIn = tokenObj.expires_in;
            var duration = TimeSpan.FromSeconds(expiresIn);

            var userRoles = await _roleRepository.GetUserRolesAsync(user);

            var token = _tokenService.GenerateToken(user.Id, userRoles, duration);

            return SetCookieAndRedirect(token, expiresIn);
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
