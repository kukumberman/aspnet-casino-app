using Api.Models;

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
    }
}
