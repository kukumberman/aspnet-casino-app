using System.Text;
using System.Text.RegularExpressions;
using Api.Database;
using Api.Database.Models;
using Api.Services;
using Api.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

namespace Api.Controllers
{
    public sealed class RollsPageController : ControllerBase
    {
        public static string DateFormat = "yyyy-MM-dd";

        private static Regex RegexTableHead = new Regex("<thead>(.+?)<\\/thead>");
        public static Regex RegexTableBody = new Regex("<tbody>(.*?)<\\/tbody>");

        private readonly PhysicalFileProvider _fileProvider;
        private readonly CasinoDbContext _dbContext;
        private readonly RouletteService _rouletteService;

        public RollsPageController(
            PhysicalFileProvider fileProvider,
            CasinoDbContext dbContext,
            RouletteService rouletteService
        )
        {
            _fileProvider = fileProvider;
            _dbContext = dbContext;
            _rouletteService = rouletteService;
        }

        [HttpGet("/rolls.php")]
        public async Task<IActionResult> Index([FromQuery] string date)
        {
            IActionResult Html(string htmlString)
            {
                return Content(htmlString, "text/html");
            }

            var baseUrl = Path.Combine(_fileProvider.Root, "rolls.php");

            var htmlString = System.IO.File.ReadAllText(baseUrl);

            if (DateOnly.TryParseExact(date, DateFormat, out var dateValue))
            {
                var rollAtDate = await _dbContext
                    .RouletteRollsAtDate.Include(x => x.Rolls)
                    .FirstOrDefaultAsync(x => x.Date == dateValue);

                if (rollAtDate != null)
                {
                    var includeLast = _rouletteService.IsBusy();

                    var dateToday = DateOnly.FromDateTime(DateTime.UtcNow);

                    if (rollAtDate.Date != dateToday)
                    {
                        includeLast = true;
                    }

                    var rollsCount = rollAtDate.Rolls.Count;
                    var index = 0;
                    var count = includeLast ? rollsCount : rollsCount - 1;
                    var rollsToRender = rollAtDate.Rolls.GetRange(index, count);

                    return Html(StringifySecondTable(htmlString, rollsToRender));
                }
            }

            var rolls = await _dbContext
                .RouletteRollsAtDate.OrderByDescending(x => x.Id)
                .Include(x => x.Rolls)
                .ToListAsync();

            return Html(StringifyFirstTable(htmlString, rolls));
        }

        private static string GenerateTableHeadInnerHtml(IList<string> values)
        {
            return $"<tr>{string.Join("", values.Select(str => $"<th>{str}</th>"))}</tr>";
        }

        public static string CreateEmptyTableRow(int colspan)
        {
            return $"<tr class=\"odd\"><td valign=\"top\" colspan=\"{colspan}\" class=\"dataTables_empty\">No data available in table</td></tr>";
        }

        private static string StringifyFirstTable(
            string htmlString,
            List<RouletteRollsAtDate> rolls
        )
        {
            var theadValues = new string[] { "Date", "Server Seed", "Lottery", "Rolls" };

            var theadInnerHtml = GenerateTableHeadInnerHtml(theadValues);
            var tbodyInnerHtml =
                rolls.Count == 0
                    ? CreateEmptyTableRow(theadValues.Length)
                    : RollTableFirst.GetHtmlContents(rolls);

            var outputHtml = htmlString;

            outputHtml = RegexTableHead.Replace(outputHtml, $"<thead>{theadInnerHtml}</thead>");
            outputHtml = RegexTableBody.Replace(outputHtml, $"<tbody>{tbodyInnerHtml}</tbody>");

            return outputHtml;
        }

        private static string StringifySecondTable(
            string htmlString,
            List<RouletteRollSingle> rolls
        )
        {
            var theadValues = new List<string> { "Time", "Round", };

            theadValues.AddRange(
                Enumerable.Range(0, RollTableSecond.PageSize).Select(n => n.ToString())
            );

            var theadInnerHtml = GenerateTableHeadInnerHtml(theadValues);
            var tbodyInnerHtml =
                rolls.Count == 0
                    ? CreateEmptyTableRow(theadValues.Count)
                    : RollTableSecond.GetHtmlContents(rolls);

            var outputHtml = htmlString;

            outputHtml = RegexTableHead.Replace(outputHtml, $"<thead>{theadInnerHtml}</thead>");
            outputHtml = RegexTableBody.Replace(outputHtml, $"<tbody>{tbodyInnerHtml}</tbody>");

            return outputHtml;
        }
    }

    public static class RollTableFirst
    {
        public static string GetHtmlContents(List<RouletteRollsAtDate> rolls)
        {
            var sb = new StringBuilder();

            sb.Append(RollToPrivateHtmlString(rolls[0]));

            for (int i = 1; i < rolls.Count; i++)
            {
                sb.Append(RollToPublicHtmlString(rolls[i]));
            }

            return sb.ToString();
        }

        public static string RollToPrivateHtmlString(RouletteRollsAtDate roll)
        {
            return CreateTableRow(
                GetRollDateString(roll),
                CreateTableDataRed(),
                roll.Lottery,
                GetRollRangeString(roll)
            );
        }

        public static string RollToPublicHtmlString(RouletteRollsAtDate roll)
        {
            return CreateTableRow(
                GetRollDateString(roll),
                CreateTableDataGreen(roll.ServerSeed),
                roll.Lottery,
                GetRollRangeString(roll)
            );
        }

        public static string GetRollDateString(RouletteRollsAtDate roll)
        {
            return roll.Date.ToString(RollsPageController.DateFormat);
        }

        public static string GetRollRangeString(RouletteRollsAtDate roll)
        {
            var count = roll.Rolls.Count;

            if (count == 0)
            {
                return "undefined";
            }

            var firstRoll = roll.Rolls[0].RoundId;
            var lastRoll = roll.Rolls[^1].RoundId;

            return string.Format("{0}-{1}", firstRoll, lastRoll);
        }

        public static string CreateTableDataRed()
        {
            return "<td><b class=\"text-danger\"><i class=\"fa fa-lock fa-fw\"></i> SERVER SEED IN USE</b></td>";
        }

        public static string CreateTableDataGreen(string serverSeed)
        {
            return $"<td><b class=\"text-success\"><i class=\"fa fa-check-circle fa-fw\"></i> {serverSeed}</b></td>";
        }

        public static string CreateTableRow(string date, string td, string lottery, string rolls)
        {
            return $"<tr><td>{date}</td>{td}<td>{lottery}</td><td><a href=\"?date={date}\">{rolls}</a></td></tr>";
        }
    }

    public static class RollTableSecond
    {
        public static int PageSize = 10;

        private static readonly string HtmlTdEmpty = CreateTd(string.Empty);
        private static readonly string[] HtmlTdRoll = new string[15];

        static RollTableSecond()
        {
            for (int i = 0; i < HtmlTdRoll.Length; i++)
            {
                HtmlTdRoll[i] = CreateTdWithRoll(i);
            }
        }

        public static string GetHtmlContents(List<RouletteRollSingle> rolls)
        {
            var startRound = rolls[0].RoundId;
            var endRound = rolls[^1].RoundId;

            GetTableSplitData(
                startRound,
                endRound,
                out var rowCount,
                out var skip,
                out var lastCount
            );

            var sb = new StringBuilder();

            // first row
            var firstRowSize = Math.Min(PageSize - (startRound % PageSize), PageSize);
            firstRowSize = Math.Min(firstRowSize, rolls.Count);
            var firstRowSkipEnd = PageSize - firstRowSize - skip;
            sb.Append(CreateRow(rolls, skip, firstRowSkipEnd, 0, firstRowSize));

            // middle rows
            if (rowCount >= 3)
            {
                for (int i = 1, length = rowCount - 1; i < length; i++)
                {
                    var startIndex = i * PageSize - skip;
                    sb.Append(CreateRow(rolls, 0, 0, startIndex, PageSize));
                }
            }

            // last row
            if (rowCount >= 2)
            {
                var startIndex = (rowCount - 1) * PageSize - skip;
                var skinAtEnd = PageSize - lastCount;
                sb.Append(CreateRow(rolls, 0, skinAtEnd, startIndex, lastCount));
            }

            return sb.ToString();
        }

        public static void GetTableSplitData(
            int startRound,
            int endRound,
            out int rowCount,
            out int skip,
            out int lastCount
        )
        {
            // https://web.archive.org/web/20151105031844/http://www.csgodouble.com/rolls.php?date=2015-10-27
            // var temp = Array.from(document.querySelectorAll("table > tbody > tr"))

            // 4316-6473
            // first row: 6 empty - 4 full
            // last row: 4 full - 6 empty
            // row count = 217

            skip = startRound % PageSize;
            lastCount = (endRound % PageSize) + 1;
            var b = PageSize - lastCount;

            var total = endRound - startRound + skip + b;

            rowCount = (int)Math.Ceiling(total / (float)PageSize);
        }

        public static string GetBallClassName(int roll)
        {
            if (roll == RouletteUtility.Green)
            {
                return "ball-0";
            }

            if (roll >= RouletteUtility.RedLower && roll <= RouletteUtility.RedUpper)
            {
                return "ball-1";
            }

            if (roll >= RouletteUtility.BlackLower && roll <= RouletteUtility.BlackUpper)
            {
                return "ball-8";
            }

            return string.Empty;
        }

        public static string GetBallClassNameFromColorIndex(int index)
        {
            if (index == RouletteUtility.Green)
            {
                return "ball-0";
            }

            if (index == RouletteUtility.RedIndex)
            {
                return "ball-1";
            }

            if (index == RouletteUtility.BlackIndex)
            {
                return "ball-8";
            }

            return string.Empty;
        }

        public static string CreateTd(string text)
        {
            return $"<td>{text}</td>";
        }

        public static string CreateTdWithRoll(int roll)
        {
            return $"<td class=\"td-val {GetBallClassName(roll)}\">{roll}</td>";
        }

        public static string StringifyRollTime(TimeOnly time)
        {
            return time.ToLongTimeString();
        }

        public static string StringifyRound(int round)
        {
            int prefix = round / PageSize;
            return string.Format("{0}_", prefix);
        }

        public static string CreateRow(
            List<RouletteRollSingle> rolls,
            int skipAtStart,
            int skipAtEnd,
            int startIndex,
            int count
        )
        {
            var firstRoll = rolls[startIndex];

            var sb = new StringBuilder();

            sb.Append(CreateTd(StringifyRollTime(firstRoll.Time)));
            sb.Append(CreateTd(StringifyRound(firstRoll.RoundId)));

            for (int i = 0; i < skipAtStart; i++)
            {
                sb.Append(HtmlTdEmpty);
            }

            for (int i = 0; i < count; i++)
            {
                var j = startIndex + i;
                var roll = rolls[j];

                sb.Append(HtmlTdRoll[roll.RolledNumber]);
            }

            for (int i = 0; i < skipAtEnd; i++)
            {
                sb.Append(HtmlTdEmpty);
            }

            return $"<tr>{sb}</tr>";
        }
    }
}
