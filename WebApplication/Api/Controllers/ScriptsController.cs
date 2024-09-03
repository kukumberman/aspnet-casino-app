using System.Security.Claims;
using System.Text.Json;
using Api.Database;
using Api.Middleware;
using Api.Models;
using Api.Models.Legacy;
using Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public sealed class ScriptsController : ControllerBase
    {
        private readonly StaticItemStorage _staticItemStorage;
        private readonly CasinoDbContext _dbContext;
        private readonly TokenService _tokenService;
        private readonly UserCustomMiddleware _userMiddleware;
        private readonly PromocodeService _promocodeService;

        public ScriptsController(
            StaticItemStorage staticItemStorage,
            CasinoDbContext dbContext,
            TokenService tokenService,
            UserCustomMiddleware userMiddleware,
            PromocodeService promocodeService
        )
        {
            _staticItemStorage = staticItemStorage;
            _dbContext = dbContext;
            _tokenService = tokenService;
            _userMiddleware = userMiddleware;
            _promocodeService = promocodeService;
        }

        [HttpGet("getToken.php")]
        public async Task<IActionResult> GetToken()
        {
            // "nologin" if cookie is null
            // "max" if server is full

            IActionResult NoLogin() => Ok("nologin");

            if (!Request.Cookies.TryGetValue(LoginController.CookieKey, out var cookieValue))
            {
                return NoLogin();
            }

            var userClaims = _tokenService.ValidateToken(cookieValue);

            if (userClaims == null)
            {
                return NoLogin();
            }

            var claimUserId = userClaims.FindFirst(ClaimTypes.NameIdentifier);

            if (claimUserId == null)
            {
                return NoLogin();
            }

            var userId = claimUserId.Value;

            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return NoLogin();
            }

            return Ok(cookieValue);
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
        public async Task<IActionResult> Redeem([FromQuery] string? code)
        {
            IActionResult ResponseSuccess(int creditsAmount)
            {
                return Ok(JsonStringify(new { success = true, credits = creditsAmount }));
            }

            IActionResult ResponseError(string message)
            {
                return Ok(JsonStringify(new { success = false, error = message }));
            }

            // https://www.youtube.com/watch?v=MofoZP5oczw
            var message1 = "Due to excessive spam the referral system is currently disabled.";

            // https://www.youtube.com/watch?v=xNVoKy-0NhQ
            var message2 = "You cannot redeem your own referral code.";

            // https://www.youtube.com/watch?v=T9S1kHU82gA&t=29s
            var message3 = "You have already redeemed a code. Only 1 code allowed per account.";

            var user = await _userMiddleware.GetUserFromCookie(Request);

            if (user == null)
            {
                return ResponseError("Unauthorized");
            }

            if (code == null)
            {
                code = string.Empty;
            }

            var promocode = await _promocodeService.GetPromocode(code);

            if (promocode == null)
            {
                return ResponseError("Invalid code");
            }

            if (promocode.UserId == user.Id)
            {
                return ResponseError(message2);
            }

            if (await _promocodeService.IsCodeAlreadyRedeemedByUser(user))
            {
                return ResponseError(message3);
            }

            await _promocodeService.ImmediatelyRedeemCodeByUser(user, promocode);

            var socket = WebSocketController.GetSocketByUserId(user.Id);

            if (socket != null)
            {
                var response = new BalanceServerMessage { balance = user.Balance };
                await WebSocketController.SendJsonObjectAsync(socket, response);
            }

            return ResponseSuccess(promocode.Amount);
        }

        [HttpPost("_collect.php")]
        public IActionResult Collect()
        {
            return Ok("todo");
        }

        [HttpPost("_changecode.php")]
        public async Task<IActionResult> ChangeCode([FromQuery] string code)
        {
            // https://www.youtube.com/watch?v=0E-RksBn4tc

            var user = await _userMiddleware.GetUserFromCookie(Request);

            if (user == null)
            {
                return Unauthorized();
            }

            if (!_promocodeService.Prevalidate(code))
            {
                return BadRequest("code validation failed, try different one");
            }

            var existingPromocode = await _promocodeService.GetPromocode(code);

            if (existingPromocode != null)
            {
                return BadRequest("code exists, try different one");
            }

            var userPromocode = await _promocodeService.GetPromocodeOfUser(user);

            if (userPromocode != null)
            {
                await _promocodeService.UpdateExistingCode(userPromocode, code);
            }
            else
            {
                userPromocode = await _promocodeService.AddPromocode(user, code, 500);
            }

            return Ok(userPromocode.TextValue);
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
            // https://www.youtube.com/watch?v=vP9wJSjRrnI&t=160

            const string ViewFormat =
                "steam://rungame/730/76561202255233023/+csgo_econ_action_preview {0}";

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
