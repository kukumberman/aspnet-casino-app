using Api.Controllers;
using Api.Models;
using Api.Models.Legacy;
using Microsoft.EntityFrameworkCore;
using System.Net.WebSockets;

namespace Api.Utils
{
    public sealed class WebsocketMessageListener
    {
        private readonly WebSocket _socket;
        private readonly string _userId;
        private readonly IServiceProvider _serviceProvider;

        private readonly CasinoDbContext _dbContext;

        public WebsocketMessageListener(
            WebSocket socket,
            string userId,
            IServiceProvider serviceProvider
        )
        {
            _socket = socket;
            _userId = userId;
            _serviceProvider = serviceProvider;

            _dbContext = _serviceProvider.GetService<CasinoDbContext>()!;
        }

        [Message(MessageTypes.Chat)]
        public async Task OnChat(ChatClientMessage message)
        {
            // Dima:
            // it will NOT execute this method when "lang" is number

            var user = await GetUser();

            if (user == null)
            {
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
        public void OnBet(BetClientMessage message)
        {
            // Dima
            // it will NOT execute this method when "amount" is string
            // int.Parse("1.1e+3", NumberStyles.Float);
        }

        [Message(MessageTypes.Balance)]
        public async Task OnBalance(BalanceClientMessage message)
        {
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
    }
}
