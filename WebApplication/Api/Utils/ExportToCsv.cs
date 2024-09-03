using System.Text;
using Api.Database.Models;

namespace Api.Utils
{
    public static class ExportToCsv
    {
        private const string Separator = ",";

        public static string Stringify(IReadOnlyList<RouletteRollsAtDate> rollsAtDate)
        {
            var entries = new string[4];

            entries[0] = "ServerSeed";
            entries[1] = "Lottery";
            entries[2] = "RoundId";
            entries[3] = "RolledNumber";

            var sb = new StringBuilder();

            sb.AppendLine(string.Join(Separator, entries));

            foreach (var rollAtDate in rollsAtDate)
            {
                entries[0] = rollAtDate.ServerSeed;
                entries[1] = rollAtDate.Lottery;

                foreach (var roll in rollAtDate.Rolls)
                {
                    entries[2] = $"{roll.RoundId}";
                    entries[3] = $"{roll.RolledNumber}";

                    sb.AppendLine(string.Join(Separator, entries));
                }
            }

            return sb.ToString();
        }
    }
}
