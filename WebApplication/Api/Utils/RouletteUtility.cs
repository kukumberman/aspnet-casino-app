using Api.Database.Models;

namespace Api.Utils
{
    public static class RouletteUtility
    {
        public const int InvalidIndex = -1;
        public const int GreenIndex = 0;
        public const int RedIndex = 1;
        public const int BlackIndex = 2;

        public const int Green = 0;
        public const int RedLower = 1;
        public const int RedUpper = 7;
        public const int BlackLower = 8;
        public const int BlackUpper = 14;

        public const int RedOrBlackMultiplier = 2;
        public const int GreenMultiplier = 14;

        public static readonly string[] PrettyColor = ["0-0", "1-7", "8-14"];

        public static int RollNumberToColorIndex(int number)
        {
            if (number == Green)
            {
                return GreenIndex;
            }

            if (number >= RedLower && number <= RedUpper)
            {
                return RedIndex;
            }

            if (number >= BlackLower && number <= BlackUpper)
            {
                return BlackIndex;
            }

            return InvalidIndex;
        }

        public static int GetBetProfit(UserBet bet, bool useTotal)
        {
            var winColorIndex = RollNumberToColorIndex(bet.Round.RolledNumber);

            if (winColorIndex == InvalidIndex)
            {
                // Dima: this should never happen
                return 0;
            }

            if (bet.ColorIndex != winColorIndex)
            {
                return -1 * bet.Amount;
            }

            if (bet.ColorIndex == GreenIndex)
            {
                var greenTotal = bet.Amount * GreenMultiplier;

                if (useTotal)
                {
                    return greenTotal;
                }

                return greenTotal - bet.Amount;
            }

            var total = bet.Amount * RedOrBlackMultiplier;

            if (useTotal)
            {
                return total;
            }

            return total - bet.Amount;
        }

        public static bool IsWinnerBet(UserBet bet)
        {
            return RollNumberToColorIndex(bet.Round.RolledNumber) == bet.ColorIndex;
        }

        public static int GetColorIndex(int lower, int upper)
        {
            if (lower == RedLower && upper == RedUpper)
            {
                return RedIndex;
            }

            if (lower == Green && upper == Green)
            {
                return GreenIndex;
            }

            if (lower == BlackLower && upper == BlackUpper)
            {
                return BlackIndex;
            }

            return InvalidIndex;
        }

        public static int GetTotalBets(IList<UserBet> bets)
        {
            return bets.Count;
        }

        public static int GetTotalCoinsBet(IList<UserBet> bets)
        {
            var sum = 0;

            for (int i = 0; i < bets.Count; i++)
            {
                sum += bets[i].Amount;
            }

            return sum;
        }

        public static int GetBiggestBet(IList<UserBet> bets)
        {
            if (bets.Count == 0)
            {
                return 0;
            }

            var bet = bets.OrderByDescending(x => x.Amount).First();

            return bet.Amount;
        }

        public static int GetBiggestWin(IList<UserBet> bets)
        {
            if (bets.Count == 0)
            {
                return 0;
            }

            return bets.Where(IsWinnerBet)
                .Select(x => GetBetProfit(x, true))
                .OrderByDescending(x => x)
                .FirstOrDefault();
        }
    }
}
