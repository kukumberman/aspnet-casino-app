using Api.Models;
using Api.Models.Legacy;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public sealed class ScriptsController : ControllerBase
    {
        private readonly StaticItemStorage _staticItemStorage;

        public ScriptsController(StaticItemStorage staticItemStorage)
        {
            _staticItemStorage = staticItemStorage;
        }

        [HttpGet("getToken.php")]
        public IActionResult GetToken()
        {
            // "nologin" if cookie is null
            // "max" if server is full

            if (Request.Cookies.TryGetValue(LoginController.CookieKey, out var cookieValue))
            {
                // todo
                // fetch discord user from token
                // create user in database if not exists
                // generate server signed id and write to response 
                return Ok(cookieValue);
            }

            return Ok("nologin");
        }

        [HttpGet("_get_bank.php")]
        public IActionResult GetBank()
        {
            var bank = new Bank
            {
                success = true,
                balance = 11222,
                items = GetBankItems(),
                fromcache = false,
            };

            var json = JsonStringify(bank);

            return Ok(json);
        }

        [HttpGet("_get_inv.php")]
        public IActionResult GetInventory()
        {
            var bank = new Bank
            {
                success = true,
                balance = 0,
                items = [],
                fromcache = false,
            };

            var json = JsonStringify(bank);

            return Ok(json);
        }

        [HttpGet("_withdraw.php")]
        public IActionResult Withdraw(
            [FromQuery] string assetids,
            [FromQuery] string tradeurl,
            [FromQuery] int checksum,
            [FromQuery] string remember
        )
        {
            var json = JsonStringify(
                new
                {
                    success = true,
                    bot = "123",
                    code = 456,
                    amount = 123456,
                    tid = "tid",
                    state = 0, // [2, 3, 4, 9]
                }
            );

            return Ok(json);
        }

        [HttpGet("_deposit.php")]
        public IActionResult Deposit(
            [FromQuery] string assetids,
            [FromQuery] string tradeurl,
            [FromQuery] int checksum,
            [FromQuery] string remember
        )
        {
            var json = JsonStringify(
                new
                {
                    success = true,
                    bot = "123",
                    code = 456,
                    amount = 123456,
                    tid = "tid",
                    state = 0, // [2, 3, 4, 9]
                }
            );

            return Ok(json);
        }

        [HttpGet("_confirm.php")]
        public IActionResult Confirm([FromQuery] string tid)
        {
            var json = JsonStringify(
                new
                {
                    success = true,
                    action = "accept",
                    result = "result"
                }
            );

            return Ok(json);
        }

        [HttpGet("_redeem.php")]
        public IActionResult Redeem([FromQuery] string code)
        {
            var json = JsonStringify(
                new
                {
                    success = true,
                    credits = 500
                }
            );

            return Ok(json);
        }

        [HttpPost("_collect.php")]
        public IActionResult Collect()
        {
            return Ok("todo");
        }

        [HttpPost("_changecode.php")]
        public IActionResult ChangeCode()
        {
            return Ok("todo");
        }

        [HttpPost("_support.php")]
        public IActionResult Support()
        {
            return Ok("todo");
        }

        private static string JsonStringify(object obj)
        {
            return JsonSerializer.Serialize(obj);
        }

        private List<BankItem> GetBankItems()
        {
            const string ViewFormat = "steam://rungame/730/76561202255233023/+csgo_econ_action_preview {0}";

            // Dima:
            // there should be numbers instead of underscore
            // since real item is dependant on user inventory there is no way to obtain numbers
            // static items are just placeholders

            string viewInvalid = string.Format(ViewFormat, "S_A_D");

            var list = new List<BankItem>();

            for (int i = 0; i < _staticItemStorage.Items.Count; i++)
            {
                var staticItem = _staticItemStorage.Items[i];

                var dynamicItem = new BankItem
                {
                    assetid = $"{i}",
                    botid = 1,
                    view = viewInvalid,
                    img = staticItem.Url,
                    name = staticItem.Name,
                    price = staticItem.Price * 10,
                };

                list.Add(dynamicItem);
            }

            return list;
        }
    }
}
