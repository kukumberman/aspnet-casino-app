using System.Text;
using Api.Database.Models;
using Api.Middleware;
using Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;

namespace Api.Controllers
{
    public sealed class TransfersPageController : ControllerBase
    {
        private readonly PhysicalFileProvider _fileProvider;
        private readonly BalanceTransferService _balanceTransferService;
        private readonly UserCustomMiddleware _userMiddleware;

        public TransfersPageController(
            PhysicalFileProvider fileProvider,
            BalanceTransferService balanceTransferService,
            UserCustomMiddleware userMiddleware
        )
        {
            _fileProvider = fileProvider;
            _balanceTransferService = balanceTransferService;
            _userMiddleware = userMiddleware;
        }

        [HttpGet("/transfers.php")]
        public async Task<IActionResult> Index()
        {
            IActionResult Html(string htmlString)
            {
                return Content(htmlString, "text/html");
            }

            var baseUrl = Path.Combine(_fileProvider.Root, "transfers.php");

            var htmlString = System.IO.File.ReadAllText(baseUrl);

            IList<BalanceTransfer> transfers = [];

            var user = await _userMiddleware.GetUserFromCookie(Request);

            if (user != null)
            {
                transfers = await _balanceTransferService.GetTransfersOfUser(user);

                foreach (var t in transfers)
                {
                    if (t.Sender == user.Id)
                    {
                        t.Sender = "YOU";
                    }

                    if (t.Receiver == user.Id)
                    {
                        t.Receiver = "YOU";
                    }
                }
            }

            return Html(StringifyTable(htmlString, transfers));
        }

        private static string StringifyTable(string htmlString, IList<BalanceTransfer> transfers)
        {
            var tbodyInnerHtml =
                transfers.Count == 0 ? string.Empty : TransfersTable.GetHtmlContents(transfers);

            var outputHtml = htmlString;

            outputHtml = RollsPageController.RegexTableBody.Replace(
                outputHtml,
                $"<tbody>{tbodyInnerHtml}</tbody>"
            );

            return outputHtml;
        }

        public static class TransfersTable
        {
            public static string GetHtmlContents(IList<BalanceTransfer> transfers)
            {
                var sb = new StringBuilder();

                for (int i = 0; i < transfers.Count; i++)
                {
                    sb.Append(TransfersToHtmlString(transfers[i]));
                }

                return sb.ToString();
            }

            public static string TransfersToHtmlString(BalanceTransfer transfer)
            {
                var transferId = RollTableSecond.CreateTd($"{transfer.Id}");
                var from = RollTableSecond.CreateTd(transfer.Sender);
                var to = RollTableSecond.CreateTd(transfer.Receiver);
                var amount = RollTableSecond.CreateTd($"{transfer.Amount}");
                var note = RollTableSecond.CreateTd(transfer.Note);
                var time = RollTableSecond.CreateTd(
                    transfer.DateTime.ToString(BetsPageController.DateTimeFormat)
                );

                var sb = new StringBuilder();

                sb.Append("<tr>");

                sb.Append(transferId);
                sb.Append(from);
                sb.Append(to);
                sb.Append(amount);
                sb.Append(note);
                sb.Append(time);

                sb.Append("</tr>");

                return sb.ToString();
            }
        }
    }
}
