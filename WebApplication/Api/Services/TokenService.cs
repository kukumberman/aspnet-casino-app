using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Api.Services
{
    public sealed class TokenService
    {
        private readonly SymmetricSecurityKey _key;

        public TokenService(string jwtSigningKey)
        {
            _key = CreateKey(jwtSigningKey);
        }

        public string GenerateToken(string userId, IList<string> roles, TimeSpan duration)
        {
            var claimId = new Claim(ClaimTypes.NameIdentifier, userId);

            var claims = new List<Claim> { claimId };
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha512Signature);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.Now.AddSeconds(duration.TotalSeconds),
                SigningCredentials = credentials,
            };

            var tokenHandler = new JwtSecurityTokenHandler();

            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }

        public static SymmetricSecurityKey CreateKey(string data)
        {
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(data));
        }

        public TokenValidationParameters GetTokenValidationParameters()
        {
            return new TokenValidationParameters
            {
                ValidateAudience = false,
                ValidateIssuer = false,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                IssuerSigningKey = _key,
                ClockSkew = TimeSpan.Zero,
            };
        }

        public ClaimsPrincipal? ValidateToken(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();

                var validationParameters = GetTokenValidationParameters();

                var claimsPrincipal = tokenHandler.ValidateToken(
                    token,
                    validationParameters,
                    out var _
                );

                return claimsPrincipal;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
