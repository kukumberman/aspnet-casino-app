namespace Api.Models.Legacy
{
    public static class MessageTypes
    {
        public const string Chat = "chat";
        public const string Bet = "bet";
        public const string Balance = "balance";
        public const string Logins = "logins";
        public const string Error = "error";
        public const string Alert = "alert";
        public const string Hello = "hello";
        public const string BetConfirm = "betconfirm";
        public const string PreRoll = "preroll";
        public const string Roll = "roll";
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

        public bool IsRed() => lower == 1 && upper == 7;

        public bool IsGreen() => lower == 0 && upper == 0;

        public bool IsBlack() => lower == 8 && upper == 14;

        public bool IsWinner(int number)
        {
            return lower <= number && number <= upper;
        }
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

    public sealed class ErrorServerMessage
    {
        public string type => MessageTypes.Error;
        public string error { get; set; }
        public bool? enable { get; set; }
    }

    public sealed class AlertServerMessage
    {
        public string type => MessageTypes.Alert;
        public string alert { get; set; }
        public int? maxbet { get; set; }
        public int? balance { get; set; }
    }

    public sealed class BetServerMessage
    {
        public sealed class BetObject
        {
            public string user { get; set; }
            public int lower { get; set; }
            public int upper { get; set; }
            public int amount { get; set; }
            public string icon { get; set; }
            public string name { get; set; }
        }

        public string type => MessageTypes.Bet;
        public BetObject bet { get; set; }
        public int[] sums { get; set; }
    }

    public sealed class HelloServerMessage
    {
        public sealed class RollObject
        {
            public int roll { get; set; }
            public int rollid { get; set; }
        }

        public string type => MessageTypes.Hello;
        public int count { get; set; }
        public string user { get; set; }
        public int rank { get; set; }
        public int balance { get; set; }
        public List<RollObject> rolls { get; set; }
        public float last_wobble { get; set; }
        public int maxbet { get; set; }
        public int minbet { get; set; }
        public int br { get; set; }
        public int accept { get; set; }
        public int chat { get; set; }
        public int chatb { get; set; }
    }

    public sealed class BetConfirmServerMessage
    {
        public sealed class BetObject
        {
            public int lower { get; set; }
            public int upper { get; set; }
            public int amount { get; set; }
            public int betid { get; set; }
        }

        public string type => MessageTypes.BetConfirm;
        public int balance { get; set; }
        public BetObject bet { get; set; }
        public int mybr { get; set; }
        public int br { get; set; }
        public int exec { get; set; }
    }

    public sealed class PreRollServerMessage
    {
        public string type => MessageTypes.PreRoll;
        public int totalbets { get; set; }
        public int inprog { get; set; }
        public int[] sums { get; set; }
    }

    public sealed class RollServerMessage
    {
        public sealed class NetObject
        {
            public int lower { get; set; }
            public int upper { get; set; }
            public int swon { get; set; }
            public int samount { get; set; }
        }

        public string type => MessageTypes.Roll;
        public int rollid { get; set; }
        public int roll { get; set; }
        public float wobble { get; set; }
        public NetObject[] nets { get; set; }
        public int won { get; set; }
        public int balance { get; set; }
        public int count { get; set; }
        public int wait { get; set; }
    }
}
