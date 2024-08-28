namespace Api.Database.Models
{
    public sealed class User
    {
        public string Id { get; set; }
        public string? DiscordId { get; set; }
        public string? SteamID64 { get; set; }
        public string Name { get; set; }
        public int Balance { get; set; }
        public string? Avatar184 { get; set; }
        public string? Avatar32 { get; set; }
        public int Rank { get; set; }
        public string? Promocode { get; set; }
    }
}
