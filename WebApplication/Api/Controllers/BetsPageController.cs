using System.Text;
using Api.Database;
using Api.Database.Models;
using Api.Middleware;
using Api.Services;
using Api.Utils;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

namespace Api.Controllers
{
    public sealed class BetsPageController : ControllerBase
    {
        public static string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";

        private static int[] Numbers = new int[4];

        private readonly PhysicalFileProvider _fileProvider;
        private readonly CasinoDbContext _dbContext;
        private readonly UserCustomMiddleware _userMiddleware;
        private readonly RouletteService _rouletteService;

        public BetsPageController(
            PhysicalFileProvider fileProvider,
            CasinoDbContext dbContext,
            UserCustomMiddleware userMiddleware,
            RouletteService rouletteService
        )
        {
            _fileProvider = fileProvider;
            _dbContext = dbContext;
            _userMiddleware = userMiddleware;
            _rouletteService = rouletteService;
        }

        [HttpGet("/bets.php")]
        public async Task<IActionResult> Index()
        {
            IActionResult Html(string htmlString)
            {
                return Content(htmlString, "text/html");
            }

            var baseUrl = Path.Combine(_fileProvider.Root, "bets.php");

            var htmlString = System.IO.File.ReadAllText(baseUrl);

            var doc = new HtmlDocument();
            doc.LoadHtml(htmlString);

            IList<UserBet> bets = [];

            var user = await _userMiddleware.GetUserFromCookie(Request);

            if (user != null)
            {
                bets = await _dbContext
                    .UserBets.Where(x => x.UserId == user.Id)
                    .Include(x => x.Round)
                    .ToListAsync();

                if (!_rouletteService.IsBusy())
                {
                    var roundId = _rouletteService.GetCurrentRound();

                    bets = bets.Where(x => x.RoundId != roundId).ToArray();
                }

                // https://www.youtube.com/watch?v=GBWjO9APQ4M

                Numbers[0] = RouletteUtility.GetTotalBets(bets);
                Numbers[1] = RouletteUtility.GetTotalCoinsBet(bets);
                Numbers[2] = RouletteUtility.GetBiggestBet(bets);
                Numbers[3] = RouletteUtility.GetBiggestWin(bets);

                var table = doc.DocumentNode.SelectSingleNode("//body/div[3]/table");

                for (int i = 0; i < Numbers.Length; i++)
                {
                    var rowNode = table.ChildNodes[i];
                    var textNode = rowNode.ChildNodes[1].ChildNodes[0];
                    textNode.InnerHtml = Numbers[i].ToString();
                }

                htmlString = doc.DocumentNode.InnerHtml;
            }

            return Html(StringifyTable(htmlString, bets));
        }

        private static string StringifyTable(string htmlString, IList<UserBet> bets)
        {
            var tbodyInnerHtml = bets.Count == 0 ? string.Empty : BetsTable.GetHtmlContents(bets);

            var outputHtml = htmlString;

            outputHtml = RollsPageController.RegexTableBody.Replace(
                outputHtml,
                $"<tbody>{tbodyInnerHtml}</tbody>"
            );

            return outputHtml;
        }
    }

    public static class BetsTable
    {
        public static string GetHtmlContents(IList<UserBet> bets)
        {
            var sb = new StringBuilder();

            for (int i = 0; i < bets.Count; i++)
            {
                sb.Append(BetToHtmlString(bets[i]));
            }

            return sb.ToString();
        }

        public static string BetToHtmlString(UserBet bet)
        {
            var betid = RollTableSecond.CreateTd($"{bet.Id}");
            var rollid = RollTableSecond.CreateTd($"{bet.Round.RoundId}");
            var time = RollTableSecond.CreateTd(
                bet.DateTime.ToString(BetsPageController.DateTimeFormat)
            );
            var amount = RollTableSecond.CreateTd($"{bet.Amount}");
            var target = CreateTdWithColorIndex(bet.ColorIndex);
            var roll = CreateTdWithRollNumber(bet.Round.RolledNumber);
            var profit = CreateTdBetProfit(RouletteUtility.GetBetProfit(bet, false));

            var sb = new StringBuilder();

            sb.Append("<tr>");

            sb.Append(betid);
            sb.Append(rollid);
            sb.Append(time);
            sb.Append(amount);
            sb.Append(target);
            sb.Append(roll);
            sb.Append(profit);

            sb.Append("</tr>");

            return sb.ToString();
        }

        public static string CreateTdWithColorIndex(int index)
        {
            var ballClassName = RollTableSecond.GetBallClassNameFromColorIndex(index);

            var text =
                index == RouletteUtility.InvalidIndex
                    ? string.Empty
                    : RouletteUtility.PrettyColor[index];

            return $"<td class=\"td-val {ballClassName}\">{text}</td>";
        }

        public static string CreateTdWithRollNumber(int roll)
        {
            var ballClassName = RollTableSecond.GetBallClassName(roll);

            return $"<td class=\"td-val {ballClassName}\">{roll}</td>";
        }

        public static string CreateTdBetProfit(int amount)
        {
            var className =
                amount == 0
                    ? ""
                    : amount > 0
                        ? "text-success"
                        : "text-danger";

            var text = $"<b>{amount:+#;-#;0}</b>";

            return $"<td class=\"{className}\">{text}</td>";
        }
    }
}
