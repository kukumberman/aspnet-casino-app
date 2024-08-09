using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Api.Utils
{
    public sealed class RouletteRandom
    {
        private readonly string _serverSeed;
        private readonly string _lotto;

        public RouletteRandom(string serverSeed, string lotto)
        {
            _serverSeed = serverSeed;
            _lotto = lotto;
        }

        public int GenerateRoll(int round)
        {
            var input = string.Format("{0}-{1}-{2}", _serverSeed, _lotto, round);
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            var hash = Convert.ToHexString(hashBytes);
            var roll = uint.Parse(hash.Substring(0, 8), NumberStyles.HexNumber) % 15;
            return (int)roll;
        }
    }

    public static class RouletteRandomUtility
    {
        public static string GenerateServerSeed(DateTime dateTime, string salt)
        {
            var input = string.Format("{0}-{1}", dateTime.ToString("O"), salt);
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            var hash = Convert.ToHexString(hashBytes);
            return hash;
        }

        public static string GenerateLotto(string serverSeed)
        {
            var hashTrimmed = serverSeed.Substring(0, 8);
            var num = uint.Parse(hashTrimmed, NumberStyles.HexNumber);
            var numAsString = num.ToString().PadLeft(10, '0');
            return numAsString;
        }
    }
}
