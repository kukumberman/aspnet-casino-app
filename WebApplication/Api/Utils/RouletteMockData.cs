using Api.Database.Models;

namespace Api.Utils
{
    public static class RouletteMockData
    {
        private static int Id = 0;
        private static int RoundId = 0;

        public static List<UserBet> GetUserBets()
        {
            Id = 0;
            RoundId = 0;

            var bets = new List<UserBet>()
            {
                GenerateBet(0, RouletteUtility.BlackIndex, 1),
                GenerateBet(100, RouletteUtility.GreenIndex, 0),
                GenerateBet(200, RouletteUtility.RedIndex, 11),
                GenerateBet(300, RouletteUtility.BlackIndex, 6),
                GenerateBet(250, RouletteUtility.RedIndex, 5),
                GenerateBet(350, RouletteUtility.BlackIndex, 10),
            };

            return bets;
        }

        private static UserBet GenerateBet(int amount, int colorIndex, int rolledNumber)
        {
            Id += 1;
            RoundId += 1;

            return new UserBet
            {
                Id = Id,
                DateTime = DateTime.Now.AddSeconds(Id),
                Amount = amount,
                ColorIndex = colorIndex,
                Round = new RouletteRollSingle { RoundId = RoundId, RolledNumber = rolledNumber }
            };
        }

        public static List<BalanceTransfer> GetUserTransfers()
        {
            var id = 0;

            return new List<BalanceTransfer>
            {
                new BalanceTransfer
                {
                    Id = id++,
                    Sender = "#promo",
                    Receiver = "YOU",
                    Amount = 500,
                    Note = "TEST_500",
                    DateTime = DateTime.Now,
                },
                new BalanceTransfer
                {
                    Id = id++,
                    Sender = "#aff",
                    Receiver = "YOU",
                    Amount = 7,
                    Note = "",
                    DateTime = DateTime.Now,
                },
                new BalanceTransfer
                {
                    Id = id++,
                    Sender = "YOU",
                    Receiver = "123",
                    Amount = 111,
                    Note = "",
                    DateTime = DateTime.Now,
                },
                new BalanceTransfer
                {
                    Id = id++,
                    Sender = "123",
                    Receiver = "YOU",
                    Amount = 222,
                    Note = "",
                    DateTime = DateTime.Now,
                },
            };
        }
    }
}
