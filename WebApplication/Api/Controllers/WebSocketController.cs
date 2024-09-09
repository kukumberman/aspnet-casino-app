using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Api.Database;
using Api.Models.Legacy;
using Api.Services;
using Api.Utils;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers
{
    [ApiExplorerSettings(IgnoreApi = true)]
    public sealed class WebSocketController : ControllerBase
    {
        public static event Action<WebSocket> OnConnectionOpen;
        public static event Action<WebSocket> OnConnectionClosed;
        public static event Action<WebSocket, string> OnMessage;

        public static readonly List<WebSocket> Connections = new();
        private static readonly Dictionary<WebSocket, string> ConnectionToUserId = new();
        private static readonly Dictionary<string, WebSocket> UserIdToConnection = new();

        private readonly IServiceProvider _serviceProvider;
        private readonly TokenService _tokenService;
        private readonly ILogger _logger;

        private const int BufferLength = 1024 * 4;
        private byte[] _buffer = new byte[BufferLength];
        private List<byte> _messageBytes = new List<byte>(BufferLength);

        private MessageDispatcher _messageDispatcher = new("type");

        public WebSocketController(
            IServiceProvider serviceProvider,
            TokenService tokenService,
            ILogger<WebSocketController> logger
        )
        {
            _serviceProvider = serviceProvider;
            _tokenService = tokenService;
            _logger = logger;
        }

        [Route("/ws/{token}")]
        public async Task RequestHandler(string token)
        {
            if (!HttpContext.WebSockets.IsWebSocketRequest)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            var userClaims = _tokenService.ValidateToken(token);

            if (userClaims == null)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            var claimUserId = userClaims.FindFirst(ClaimTypes.NameIdentifier);

            if (claimUserId == null)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            var userId = claimUserId.Value;

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();

            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            RemoveAbortedConnections();

            using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();

            if (UserIdToConnection.ContainsKey(userId))
            {
                var response = new ErrorServerMessage
                {
                    error = "You already connected in other tab.",
                };

                await SendJsonObjectAsync(webSocket, response);

                await webSocket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    null,
                    HttpContext.RequestAborted
                );

                return;
            }

            var listener = new WebsocketMessageListener(webSocket, userId, _serviceProvider);

            _messageDispatcher.AddListener(listener);

            Connections.Add(webSocket);
            ConnectionToUserId.Add(webSocket, userId);
            UserIdToConnection.Add(userId, webSocket);
            OnConnectionOpen?.Invoke(webSocket);

            while (true)
            {
                var closed = await ReceiveMessage(webSocket);

                if (closed)
                {
                    Connections.Remove(webSocket);
                    ConnectionToUserId.Remove(webSocket);
                    UserIdToConnection.Remove(userId);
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

                    await _messageDispatcher.TryHandleJsonMessage(message);
                }
            }

            return false;
        }

        private void RemoveAbortedConnections()
        {
            // Dima:
            // for unknown reason when running in docker container and client closes browser page - message with CloseStatus is not recevied
            // socket connection stays present in collection with Aborted state
            // which causes memory leak in long running process

            for (int i = Connections.Count - 1; i >= 0; i--)
            {
                var socket = Connections[i];

                if (socket.State == WebSocketState.Aborted)
                {
                    Connections.RemoveAt(i);

                    if (ConnectionToUserId.Remove(socket, out var socketUserId))
                    {
                        UserIdToConnection.Remove(socketUserId);
                    }
                }
            }

            if (
                Connections.Count != ConnectionToUserId.Count
                || Connections.Count != UserIdToConnection.Count
            )
            {
                _logger.LogError("this should never happen");
            }
        }

        public static async Task SendTextAsync(WebSocket socket, string text)
        {
            if (socket.State != WebSocketState.Open)
            {
                return;
            }

            var bytes = Encoding.UTF8.GetBytes(text);
            var buffer = new ArraySegment<byte>(bytes);

            await socket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public static async Task SendJsonObjectAsync(WebSocket socket, object data)
        {
            var json = SerializeJson(data);
            await SendTextAsync(socket, json);
        }

        public static string SerializeJson(object value)
        {
            return JsonSerializer.Serialize(value);
        }

        public static string GetUserId(WebSocket socket)
        {
            return ConnectionToUserId[socket];
        }

        public static WebSocket? GetSocketByUserId(string userId)
        {
            if (UserIdToConnection.TryGetValue(userId, out WebSocket? socket))
            {
                return socket;
            }

            return null;
        }
    }
}
