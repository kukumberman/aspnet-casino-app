using Microsoft.AspNetCore.Mvc;
using System.Net.WebSockets;
using System.Text;

namespace Api.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    public sealed class WebSocketController : ControllerBase
    {
        public static event Action<WebSocket> OnConnectionOpen;
        public static event Action<WebSocket> OnConnectionClosed;
        public static event Action<WebSocket, string> OnMessage;

        public static readonly List<WebSocket> Connections = new();

        private const int BufferLength = 1024 * 4;
        private byte[] _buffer = new byte[BufferLength];
        private List<byte> _messageBytes = new List<byte>(BufferLength);

        [Route("/ws/{token}")]
        public async Task RequestHandler(string token)
        {
            if (!HttpContext.WebSockets.IsWebSocketRequest)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            Console.WriteLine(token);

            using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();

            Connections.Add(webSocket);
            OnConnectionOpen?.Invoke(webSocket);

            while (true)
            {
                var closed = await ReceiveMessage(webSocket);

                if (closed)
                {
                    Connections.Remove(webSocket);
                    OnConnectionClosed?.Invoke(webSocket);

                    break;
                }
            }
        }

        private async Task<bool> ReceiveMessage(WebSocket socket)
        {
            var result = await socket.ReceiveAsync(
                new ArraySegment<byte>(_buffer),
                CancellationToken.None
            );

            if (result.CloseStatus.HasValue)
            {
                await socket.CloseAsync(
                    result.CloseStatus.Value,
                    result.CloseStatusDescription,
                    CancellationToken.None
                );

                return true;
            }

            if (result.MessageType == WebSocketMessageType.Text)
            {
                _messageBytes.AddRange(_buffer.Take(result.Count));

                if (result.EndOfMessage)
                {
                    var message = Encoding.UTF8.GetString(_messageBytes.ToArray());
                    _messageBytes.Clear();

                    OnMessage?.Invoke(socket, message);

                    // test
                    await SendAsync(socket, message);
                }
            }

            return false;
        }

        private static async Task SendAsync(WebSocket socket, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            var buffer = new ArraySegment<byte>(bytes);

            await socket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
}
