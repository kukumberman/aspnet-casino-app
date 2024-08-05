using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Api.Utils
{
    public static class DiscordApi
    {
        private static readonly HttpClient Client = new HttpClient();

        public static async Task<(bool, JsonObject?)> ExchangeCodeForAccessToken(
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

            var json = await response.Content.ReadAsStringAsync();

            var tokenObj = JsonUtility.Deserialize<JsonObject>(json);

            return (response.IsSuccessStatusCode, tokenObj);
        }

        public static async Task<JsonObject?> GetUserFromToken(JsonObject tokenObj)
        {
            const string url = "https://discordapp.com/api/users/@me";

            var userObj = await AuthorizedHttpGet(url, tokenObj);

            return userObj;
        }

        public static async Task<JsonObject?> AuthorizedHttpGet(string url, JsonObject tokenObj)
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, url);

            var tokenType = tokenObj["token_type"].ToString();
            var token = tokenObj["access_token"].ToString();

            requestMessage.Headers.Authorization = new AuthenticationHeaderValue(tokenType, token);

            var response = await Client.SendAsync(requestMessage);

            var obj = await response.Content.ReadFromJsonAsync<JsonObject>();

            return obj;
        }
    }
}
