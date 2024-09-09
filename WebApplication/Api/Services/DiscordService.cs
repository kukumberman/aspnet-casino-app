using Api.Utils;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.WebUtilities;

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
            // Dima: returns "http://*:8080" when running in container, thats not what we want
            var feature = server.Features.Get<IServerAddressesFeature>();
            var baseUrl = feature.Addresses.ToArray()[0];
            _callbackUrl = baseUrl + CallbackPath;

            var section = configuration.GetRequiredSection("AppPrivateConfig:Discord");
            _clientId = section["ClientId"];
            _clientSecret = section["ClientSecret"];
            var baseCallbackUrl = section["BaseCallbackUrl"];

            _callbackUrl = baseCallbackUrl + CallbackPath;

            if (string.IsNullOrEmpty(baseCallbackUrl))
            {
                throw new ArgumentNullException(nameof(baseCallbackUrl));
            }

            if (string.IsNullOrEmpty(_clientId))
            {
                throw new ArgumentNullException(nameof(_clientId));
            }

            if (string.IsNullOrEmpty(_clientSecret))
            {
                throw new ArgumentNullException(nameof(_clientSecret));
            }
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

        public async Task<DiscordAccessToken?> ExchangeCodeForAccessToken(string code)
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
