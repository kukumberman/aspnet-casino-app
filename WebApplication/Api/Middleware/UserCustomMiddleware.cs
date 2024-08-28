using System.Security.Claims;
using Api.Controllers;
using Api.Database;
using Api.Database.Models;
using Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Api.Middleware
{
    public class UserCustomMiddleware
    {
        private CasinoDbContext _dbContext;
        private TokenService _tokenService;

        public UserCustomMiddleware(CasinoDbContext userRepository, TokenService tokenService)
        {
            _dbContext = userRepository;
            _tokenService = tokenService;
        }

        public async Task<User?> GetUserFromRequest(
            ClaimsPrincipal userClaims,
            Func<IQueryable<User>, IQueryable<User>>? includePredicate = null
        )
        {
            var claimUserId = userClaims.FindFirst(ClaimTypes.NameIdentifier);

            if (claimUserId == null)
            {
                return null;
            }

            var userId = claimUserId.Value;

            IQueryable<User> query = _dbContext.Users;

            if (includePredicate != null)
            {
                query = includePredicate(query);
            }

            var user = await query.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return null;
            }

            return user;
        }

        public async Task<User?> GetUserFromCookie(HttpRequest request)
        {
            if (!request.Cookies.TryGetValue(LoginController.CookieKey, out var cookieValue))
            {
                return null;
            }

            var userClaims = _tokenService.ValidateToken(cookieValue);

            if (userClaims == null)
            {
                return null;
            }

            var claimUserId = userClaims.FindFirst(ClaimTypes.NameIdentifier);

            if (claimUserId == null)
            {
                return null;
            }

            var userId = claimUserId.Value;

            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

            return user;
        }
    }
}
