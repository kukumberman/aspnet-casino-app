using System.Net.WebSockets;
using Api.Controllers;
using Api.Database;
using Api.Database.Models;
using Api.Models.Legacy;
using Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Api.Utils
{
    public sealed class WebsocketMessageListener
    {
        private readonly WebSocket _socket;
        private readonly string _userId;
        private readonly IServiceProvider _serviceProvider;

        private readonly RouletteService _rouletteService;
        private CasinoDbContext _dbContext;
        private BalanceTransferService _balanceTransferService;

        public WebsocketMessageListener(
            WebSocket socket,
            string userId,
            IServiceProvider serviceProvider
        )
        {
            _socket = socket;
            _userId = userId;
            _serviceProvider = serviceProvider;

            _rouletteService = serviceProvider.GetRequiredService<RouletteService>();
        }

        [Message(MessageTypes.Chat)]
        public async Task OnChat(ChatClientMessage message)
        {
            // Dima:
            // it will NOT execute this method when "lang" is number

            using var scope = _serviceProvider.CreateScope();
            _dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();
            _balanceTransferService =
                scope.ServiceProvider.GetRequiredService<BalanceTransferService>();

            var user = await GetUser();

            if (user == null)
            {
                return;
            }

            var args = message.msg.Split(" ");

            if (args[0] == "/send" && args.Length == 3)
            {
                var userId = args[1];
                var amount = args[2];

                var receiver = await _dbContext.Users.FirstOrDefaultAsync(u =>
                    u.SteamID64 != null && u.SteamID64 == userId
                );

                if (receiver == null)
                {
                    receiver = await _dbContext.Users.FirstOrDefaultAsync(u =>
                        u.DiscordId == userId
                    );
                }

                if (receiver == null)
                {
                    receiver = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
                }

                if (
                    receiver == null
                    || user.Id == receiver.Id
                    || !int.TryParse(amount, out var amountAsNumber)
                    || amountAsNumber <= 0
                    || amountAsNumber > user.Balance
                )
                {
                    var errorResponse = new ErrorServerMessage
                    {
                        error = "Failed to send balance",
                    };
                    await SendJsonObjectAsync(errorResponse);
                    return;
                }

                await _balanceTransferService.ImmediatelyTransfer(user, receiver, amountAsNumber);

                var alertResponse = new AlertServerMessage
                {
                    alert = $"You successfully sent {amountAsNumber} to user {userId}",
                    balance = user.Balance,
                };
                await SendJsonObjectAsync(alertResponse);

                var receiverSocket = WebSocketController.GetSocketByUserId(userId);
                if (receiverSocket != null)
                {
                    var alertResponseForReceiver = new AlertServerMessage
                    {
                        alert = $"You successfully received {amountAsNumber} from user {user.Id}",
                        balance = receiver.Balance,
                    };
                    await WebSocketController.SendJsonObjectAsync(
                        receiverSocket,
                        alertResponseForReceiver
                    );
                }

                return;
            }

            if (args[0] == "/me")
            {
                await ProfileCommandHandler(user);
                return;
            }

            var response = new ChatServerMessage
            {
                msg = message.msg,
                name = user.Name,
                icon = user.Avatar184,
                user = user.SteamID64,
                rank = user.Rank,
                lang = message.lang,
            };

            var json = WebSocketController.SerializeJson(response);

            foreach (var socket in WebSocketController.Connections)
            {
                await WebSocketController.SendTextAsync(socket, json);
            }
        }

        [Message(MessageTypes.Bet)]
        public async void OnBet(BetClientMessage message)
        {
            // Dima
            // it will NOT execute this method when "amount" is string
            // int.Parse("1.1e+3", NumberStyles.Float);

            using var scope = _serviceProvider.CreateScope();
            _dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();

            var user = await GetUser();

            if (user == null)
            {
                return;
            }

            var colorIndex = RouletteUtility.GetColorIndex(message.lower, message.upper);

            if (colorIndex == RouletteUtility.InvalidIndex)
            {
                var response = new ErrorServerMessage { error = "Bet malformed", enable = true, };

                await SendJsonObjectAsync(response);

                return;
            }

            if (message.amount <= 0)
            {
                var response = new ErrorServerMessage
                {
                    error = $"You can not bet amount of {message.amount}",
                    enable = true,
                };

                await SendJsonObjectAsync(response);

                return;
            }

            if (user.Balance == 0 || user.Balance < message.amount)
            {
                var response = new ErrorServerMessage
                {
                    error = "You don't have enough balance!",
                    enable = true,
                };

                await SendJsonObjectAsync(response);

                return;
            }

            // https://www.youtube.com/watch?v=KWiPUEDcGGw&t=32
            var message1 = "Betting for this round is closed.";

            // https://www.youtube.com/watch?v=T9S1kHU82gA&t=29s
            var message2 = "You've already placed {0}/{0} bets this roll.";

            // todo: check "message.round" instead and place for next round if possible
            if (_rouletteService.CurrentState != RouletteState.AcceptBets)
            {
                var response = new ErrorServerMessage { error = message1, enable = true, };

                await SendJsonObjectAsync(response);

                return;
            }

            var currentRound = _rouletteService.GetCurrentRound();

            var countOfUserBetsInCurrentRound = await _dbContext.UserBets.CountAsync(x =>
                x.UserId == user.Id && x.RoundId == currentRound
            );

            if (countOfUserBetsInCurrentRound == _rouletteService.MaxBetsPerRoll)
            {
                var response = new ErrorServerMessage
                {
                    error = string.Format(message2, _rouletteService.MaxBetsPerRoll),
                    enable = false,
                };

                await SendJsonObjectAsync(response);

                return;
            }

            var userBet = new UserBet
            {
                Id = _dbContext.UserBets.Count(),
                UserId = user.Id,
                RoundId = currentRound,
                DateTime = DateTime.UtcNow,
                Amount = message.amount,
                ColorIndex = colorIndex,
            };

            await _dbContext.UserBets.AddAsync(userBet);

            user.Balance -= message.amount;

            await _dbContext.SaveChangesAsync();

            var betConfirmResponse = new BetConfirmServerMessage
            {
                balance = user.Balance,
                bet = new BetConfirmServerMessage.BetObject
                {
                    lower = message.lower,
                    upper = message.upper,
                    amount = message.amount,
                    betid = userBet.Id,
                },
                mybr = countOfUserBetsInCurrentRound + 1,
                br = _rouletteService.MaxBetsPerRoll,
                exec = 100, // todo
            };
            await SendJsonObjectAsync(betConfirmResponse);

            var betResponse = new BetServerMessage
            {
                bet = new BetServerMessage.BetObject
                {
                    user = user.SteamID64,
                    lower = message.lower,
                    upper = message.upper,
                    amount = message.amount,
                    icon = user.Avatar32,
                    name = user.Name,
                },
                sums = await _rouletteService.GetSumsOfCurrentRound(),
            };

            var betJson = WebSocketController.SerializeJson(betResponse);

            foreach (var socket in WebSocketController.Connections)
            {
                await WebSocketController.SendTextAsync(socket, betJson);
            }
        }

        [Message(MessageTypes.Balance)]
        public async Task OnBalance(BalanceClientMessage message)
        {
            using var scope = _serviceProvider.CreateScope();
            _dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();

            var user = await GetUser();

            if (user == null)
            {
                return;
            }

            var response = new BalanceServerMessage { balance = user.Balance };

            await SendJsonObjectAsync(response);
        }

        private async Task SendJsonObjectAsync(object data)
        {
            await WebSocketController.SendJsonObjectAsync(_socket, data);
        }

        private async Task<User?> GetUser()
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == _userId);

            return user;
        }

        private async Task ProfileCommandHandler(User user)
        {
            var messages = new string[]
            {
                $"Id: {user.Id}",
                $"Name: {user.Name}",
                $"Balance: {user.Balance}",
                $"DiscordId: {user.DiscordId}",
                $"SteamID64: {user.SteamID64 ?? "null"}",
            };

            foreach (var text in messages)
            {
                var alertResponse = new AlertServerMessage { alert = text, balance = user.Balance };
                await SendJsonObjectAsync(alertResponse);
            }
        }
    }
}
