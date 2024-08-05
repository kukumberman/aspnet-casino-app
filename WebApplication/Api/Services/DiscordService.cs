using Api.Utils;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.WebUtilities;
using System.Text.Json.Nodes;

namespace Api.Services
{
    public sealed class DiscordService
    {
        public const string CallbackPath = "/login/discord/callback";

        private readonly string _callbackUrl;
        private readonly string _clientId;
        private readonly string _clientSecret;

        public DiscordService(IServer server, IConfiguration configuration)
        {
            var feature = server.Features.Get<IServerAddressesFeature>();
            var baseUrl = feature.Addresses.ToArray()[0];
            _callbackUrl = baseUrl + CallbackPath;

            var section = configuration.GetSection("AppPrivateConfig:Discord");
            _clientId = section["ClientId"];
            _clientSecret = section["ClientSecret"];
        }

        public string GetAuthUrl()
        {
            const string url = "https://discord.com/api/oauth2/authorize";

            var param = new Dictionary<string, string>()
            {
                { "client_id", _clientId },
                { "redirect_uri", _callbackUrl },
                { "scope", "identify" },
                { "response_type", "code" },
            };

            var uri = new Uri(QueryHelpers.AddQueryString(url, param));

            return uri.ToString();
        }

        public async Task<(bool, JsonObject?)> ExchangeCodeForAccessToken(string code)
        {
            return await DiscordApi.ExchangeCodeForAccessToken(
                _clientId,
                _clientSecret,
                _callbackUrl,
                code
            );
        }
    }
}
