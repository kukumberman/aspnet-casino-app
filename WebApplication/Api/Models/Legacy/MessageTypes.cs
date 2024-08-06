namespace Api.Models.Legacy
{
    public static class MessageTypes
    {
        public const string Chat = "chat";
        public const string Bet = "bet";
        public const string Balance = "balance";
        public const string Logins = "logins";
    }

    public sealed class ChatClientMessage
    {
        public string type => MessageTypes.Chat;
        public string msg { get; set; }
        public string lang { get; set; }
    }

    public sealed class BetClientMessage
    {
        public string type => MessageTypes.Bet;
        public int amount { get; set; }
        public int lower { get; set; }
        public int upper { get; set; }
        public int round { get; set; }
    }

    public sealed class BalanceClientMessage
    {
        public string type => MessageTypes.Balance;
    }

    public sealed class BalanceServerMessage
    {
        public string type => MessageTypes.Balance;
        public int balance { get; set; }
    }

    public sealed class ChatServerMessage
    {
        public string type => MessageTypes.Chat;
        public string msg { get; set; }
        public string name { get; set; }
        public string icon { get; set; }
        public string user { get; set; }
        public int rank { get; set; }
        public string lang { get; set; }
    }

    public sealed class LoginsServerMessage
    {
        public string type => MessageTypes.Logins;
        public int count { get; set; }
    }
}
