using Api.Controllers;
using Api.Models.Legacy;
using System.Net.WebSockets;

namespace Api.Services
{
    public sealed class MyBackgroundService : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            WebSocketController.OnConnectionOpen += WebSocketController_OnConnectionOpen;
            WebSocketController.OnConnectionClosed += WebSocketController_OnConnectionClosed;

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000);
                Console.WriteLine(DateTime.Now.ToString("O"));
            }

            WebSocketController.OnConnectionOpen -= WebSocketController_OnConnectionOpen;
            WebSocketController.OnConnectionClosed -= WebSocketController_OnConnectionClosed;
        }

        private async void WebSocketController_OnConnectionOpen(WebSocket socket)
        {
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
    }
}
