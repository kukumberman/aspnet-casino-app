using System.Net.WebSockets;
using Api.Controllers;
using Api.Database;
using Api.Models.Legacy;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public sealed class MyBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;

        private RouletteService _rouletteService;

        public MyBackgroundService(
            IServiceScopeFactory serviceScopeFactory,
            RouletteService rouletteService
        )
        {
            _serviceScopeFactory = serviceScopeFactory;
            _rouletteService = rouletteService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            WebSocketController.OnConnectionOpen += WebSocketController_OnConnectionOpen;
            WebSocketController.OnConnectionClosed += WebSocketController_OnConnectionClosed;

            while (!stoppingToken.IsCancellationRequested)
            {
                await _rouletteService.BeginRoll();
            }

            WebSocketController.OnConnectionOpen -= WebSocketController_OnConnectionOpen;
            WebSocketController.OnConnectionClosed -= WebSocketController_OnConnectionClosed;
        }

        private async void WebSocketController_OnConnectionOpen(WebSocket socket)
        {
            await SendHelloMessage(socket);

            await SendLoginsMessage();
        }

        private async void WebSocketController_OnConnectionClosed(WebSocket socket)
        {
            await SendLoginsMessage();
        }

        private static async Task SendLoginsMessage()
        {
            var response = new LoginsServerMessage
            {
                count = WebSocketController.Connections.Count
            };

            var json = WebSocketController.SerializeJson(response);

            foreach (var socket in WebSocketController.Connections)
            {
                await WebSocketController.SendTextAsync(socket, json);
            }
        }

        private async Task SendHelloMessage(WebSocket socket)
        {
            using var scope = _serviceScopeFactory.CreateScope();

            var dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();

            var userId = WebSocketController.GetUserId(socket);

            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return;
            }

            var response = new HelloServerMessage
            {
                count = _rouletteService.GetSecondsToNextRoll(out var isBusy),
                user = user.SteamID64,
                rank = user.Rank,
                balance = user.Balance,
                rolls = _rouletteService.GetRollHistory(10, isBusy),
                last_wobble = _rouletteService.LastWobble,
                maxbet = _rouletteService.MaxBet,
                minbet = _rouletteService.MinBet,
                br = _rouletteService.MaxBetsPerRoll,
                accept = _rouletteService.CountdownSeconds,
                chat = 0,
                chatb = 0,
            };

            await WebSocketController.SendJsonObjectAsync(socket, response);
        }
    }
}
