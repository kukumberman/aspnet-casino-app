using System.Net.WebSockets;
using Api.Controllers;
using Api.Models.Legacy;
using Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public sealed class RouletteService
    {
        private const int GreenIndex = 0;
        private const int RedIndex = 1;
        private const int BlackIndex = 2;

        private const int DefaultCountdownSeconds = 5;
        private const int DefaultSpinSeconds = 9;

        private DateTime _rollStartedAt;
        private List<HelloServerMessage.RollObject> _rollHistory = [];
        private RouletteRandom _random;

        private CasinoDbContext _dbContext;

        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly string _serverSeedSalt;

        public int CountdownSeconds => DefaultCountdownSeconds;
        public int PreRollSeconds => 1;
        public int SpinSeconds => DefaultSpinSeconds;
        public int MaxBetsPerRoll => 3;
        public int MinBet => 1;
        public int MaxBet => 1_000_000;
        public float LastWobble { get; private set; }
        public RouletteState CurrentState { get; private set; }

        public RouletteService(
            IServiceScopeFactory serviceScopeFactory,
            IConfiguration configuration
        )
        {
            _serviceScopeFactory = serviceScopeFactory;

            _serverSeedSalt = configuration
                .GetRequiredSection("AppPrivateConfig:Roulette:ServerSeedSalt")
                .Value;

            LastWobble = 0.5f;
        }

        public int GetSecondsToNextRoll()
        {
            var now = DateTime.UtcNow;

            var next = _rollStartedAt.AddSeconds(CountdownSeconds);

            if (now > next)
            {
                var offset = CountdownSeconds + PreRollSeconds + SpinSeconds + CountdownSeconds;
                next = _rollStartedAt.AddSeconds(offset);
            }

            var elapsed = next - now;
            var elapsedSeconds = (int)Math.Floor(elapsed.TotalSeconds);
            return elapsedSeconds;
        }

        public async Task BeginRoll()
        {
            using var scope = _serviceScopeFactory.CreateScope();
            _dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();

            var now = DateTime.UtcNow;

            if (_rollStartedAt.Date != now.Date)
            {
                var serverSeed = RouletteRandomUtility.GenerateServerSeed(
                    now.Date,
                    _serverSeedSalt
                );
                var lotto = RouletteRandomUtility.GenerateLotto(serverSeed);
                _random = new RouletteRandom(serverSeed, lotto);
            }

            _rollStartedAt = now;

            CurrentState = RouletteState.AcceptBets;
            await Task.Delay(TimeSpan.FromSeconds(CountdownSeconds));
            Spin();

            CurrentState = RouletteState.ConfirmBets;
            await BroadcastPreRoll();
            await Task.Delay(TimeSpan.FromSeconds(PreRollSeconds));

            CurrentState = RouletteState.Spin;
            await BroadcastRoll();
            await Task.Delay(TimeSpan.FromSeconds(SpinSeconds));
        }

        public List<HelloServerMessage.RollObject> GetRollHistory(int count)
        {
            return _rollHistory.TakeLast(count).ToList();
        }

        public int[] PredictRolls(int count)
        {
            var round = GetCurrentRound();

            return Enumerable
                .Range(0, count)
                .Select(n => _random.GenerateRoll(round + n))
                .ToArray();
        }

        public int[] GetSums()
        {
            int[] sums = new int[3];
            sums[RedIndex] = 200;
            sums[GreenIndex] = 100;
            sums[BlackIndex] = 300;
            return sums;
        }

        private void Spin()
        {
            int rollid = GetCurrentRound();
            int rollNumber = _random.GenerateRoll(rollid);

            LastWobble = (float)Random.Shared.NextDouble();

            var roll = new HelloServerMessage.RollObject { roll = rollNumber, rollid = rollid };

            _rollHistory.Add(roll);
        }

        private int GetCurrentRound()
        {
            return _rollHistory.Count;
        }

        private async Task BroadcastPreRoll()
        {
            // todo
            var response = new PreRollServerMessage
            {
                totalbets = 100,
                inprog = 0,
                sums = GetSums(),
            };

            var json = WebSocketController.SerializeJson(response);

            foreach (var socket in WebSocketController.Connections)
            {
                await WebSocketController.SendTextAsync(socket, json);
            }
        }

        private async Task BroadcastRoll()
        {
            var lastRoll = _rollHistory[^1];

            foreach (var socket in WebSocketController.Connections)
            {
                await SendRoll(socket, lastRoll);
            }
        }

        private async Task SendRoll(WebSocket socket, HelloServerMessage.RollObject roll)
        {
            var userId = WebSocketController.GetUserId(socket);

            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return;
            }

            var rollResponse = new RollServerMessage
            {
                rollid = roll.rollid,
                roll = roll.roll,
                wobble = LastWobble,
                nets = [], // todo
                won = 100, // todo
                balance = user.Balance,
                count = CountdownSeconds,
                wait = SpinSeconds,
            };

            await WebSocketController.SendJsonObjectAsync(socket, rollResponse);
        }
    }

    public enum RouletteState
    {
        AcceptBets,
        ConfirmBets,
        Spin
    }
}
