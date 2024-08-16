using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Utils
{
    public static class DiscordApi
    {
        private static readonly HttpClient Client = new HttpClient();

        public static async Task<DiscordAccessToken?> ExchangeCodeForAccessToken(
            string clientId,
            string clientSecret,
            string redirectUrl,
            string code
        )
        {
            const string url = "https://discordapp.com/api/oauth2/token";

            var tokenRequestParameters = new Dictionary<string, string>()
            {
                { "client_id", clientId },
                { "client_secret", clientSecret },
                { "redirect_uri", redirectUrl },
                { "code", code },
                { "grant_type", "authorization_code" },
            };

            var requestContent = new FormUrlEncodedContent(tokenRequestParameters);

            var response = await Client.PostAsync(url, requestContent);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();

            var tokenObj = JsonUtility.Deserialize<DiscordAccessToken>(json);

            return tokenObj;
        }

        public static async Task<DiscordUser?> GetUserFromToken(string accessToken)
        {
            const string url = "https://discordapp.com/api/users/@me";

            var userObj = await AuthorizedHttpGet(url, accessToken);

            if (userObj == null)
            {
                return null;
            }

            return userObj.Deserialize<DiscordUser>();
        }

        public static async Task<JsonObject?> AuthorizedHttpGet(string url, string accessToken)
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, url);

            var tokenType = "Bearer";
            var token = accessToken;

            requestMessage.Headers.Authorization = new AuthenticationHeaderValue(tokenType, token);

            var response = await Client.SendAsync(requestMessage);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var obj = await response.Content.ReadFromJsonAsync<JsonObject>();

            return obj;
        }
    }

    /// <summary>
    /// <see href="https://discord.com/developers/docs/resources/user#user-object"/>
    /// </summary>
    public sealed class DiscordUser
    {
        public string id { get; set; }
        public string username { get; set; }
        public string? global_name { get; set; }
        public string? avatar { get; set; }

        public string GetDisplayName()
        {
            return global_name ?? username;
        }
    }

    /// <summary>
    /// <see href="https://discord.com/developers/docs/topics/oauth2#authorization-code-grant-access-token-response"/>
    /// </summary>
    public sealed class DiscordAccessToken
    {
        public string token_type { get; set; }
        public string access_token { get; set; }
        public int expires_in { get; set; }
        public string refresh_token { get; set; }
        public string scope { get; set; }
    }
}
