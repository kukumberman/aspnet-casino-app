using System.Net.WebSockets;
using Api.Controllers;
using Api.Database;
using Api.Database.Models;
using Api.Models.Legacy;
using Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public sealed class RouletteService
    {
        private static readonly RollServerMessage.NetObject[] NetObjects =
        [
            new() { lower = RouletteUtility.Green, upper = RouletteUtility.Green },
            new() { lower = RouletteUtility.RedLower, upper = RouletteUtility.RedUpper },
            new() { lower = RouletteUtility.BlackLower, upper = RouletteUtility.BlackUpper },
        ];

        private static readonly List<UserBet>[] BetsByColor = [new(), new(), new()];

        private const int DefaultCountdownSeconds = 10;
        private const int DefaultSpinSeconds = 9;

        private DateTime _rollStartedAt;
        private int _currentRoundId;
        private Dictionary<string, UserCached> _cachedUsers = new();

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

        public bool IsBusy()
        {
            GetSecondsToNextRoll(out var isBusy);
            return isBusy;
        }

        public int GetSecondsToNextRoll(out bool isBusy)
        {
            isBusy = false;
            var now = DateTime.UtcNow;

            var next = _rollStartedAt.AddSeconds(CountdownSeconds);

            if (now > next)
            {
                var offset = CountdownSeconds + PreRollSeconds + SpinSeconds + CountdownSeconds;
                next = _rollStartedAt.AddSeconds(offset);
                isBusy = true;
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

                var date = DateOnly.FromDateTime(now.Date);
                var lastRollAtDate = await _dbContext.RouletteRollsAtDate.FirstOrDefaultAsync(x =>
                    x.Date == date
                );

                if (lastRollAtDate == null)
                {
                    await AddRollAtDate(serverSeed, lotto, date);
                }
            }

            _rollStartedAt = now;

            CurrentState = RouletteState.AcceptBets;
            _currentRoundId = _dbContext.RouletteRolls.Count();

            var roll = Spin();
            await AddRollToHistory(roll);
            await Task.Delay(TimeSpan.FromSeconds(CountdownSeconds));

            CurrentState = RouletteState.ConfirmBets;
            await BroadcastPreRoll();
            await Task.Delay(TimeSpan.FromSeconds(PreRollSeconds));

            await ModifyBalance();
            CurrentState = RouletteState.Spin;
            await BroadcastRoll(roll);
            await Task.Delay(TimeSpan.FromSeconds(SpinSeconds));
        }

        public List<HelloServerMessage.RollObject> GetRollHistory(int count, bool includeLast)
        {
            var rouletteRolls = _dbContext
                .RouletteRolls.OrderByDescending(x => x.RoundId)
                .Skip(includeLast ? 0 : 1)
                .Take(count)
                .ToList();

            var rolls = rouletteRolls.Select(MapRoll).ToList();

            rolls.Reverse();

            return rolls;
        }

        public int[] PredictRolls(int count)
        {
            var round = GetCurrentRound();

            return Enumerable
                .Range(0, count)
                .Select(n => _random.GenerateRoll(round + n))
                .ToArray();
        }

        public async Task<int[]> GetSumsOfCurrentRound()
        {
            var bets = await GetBetsInCurrentRound();

            return GetSums(bets);
        }

        public int[] GetSums(List<UserBet> bets)
        {
            int[] sums = new int[3];

            for (int i = 0; i < bets.Count; i++)
            {
                var bet = bets[i];
                sums[bet.ColorIndex] += bet.Amount;
            }

            return sums;
        }

        private async Task<List<UserBet>> GetBetsInCurrentRound()
        {
            var bets = await _dbContext
                .UserBets.Where(x => x.RoundId == _currentRoundId)
                .Include(x => x.Round)
                .ToListAsync();

            return bets;
        }

        private async Task AddRollAtDate(string serverSeed, string lotto, DateOnly date)
        {
            var rollAtDate = new RouletteRollsAtDate
            {
                Date = date,
                ServerSeed = serverSeed,
                Lottery = lotto,
            };

            await _dbContext.RouletteRollsAtDate.AddAsync(rollAtDate);
            await _dbContext.SaveChangesAsync();
        }

        private RouletteRollSingle Spin()
        {
            int rollid = GetCurrentRound();
            int rollNumber = _random.GenerateRoll(rollid);

            LastWobble = (float)Random.Shared.NextDouble();

            var rouletteRoll = new RouletteRollSingle
            {
                RoundId = rollid,
                RolledNumber = rollNumber,
                Time = TimeOnly.FromDateTime(DateTime.UtcNow),
            };

            return rouletteRoll;
        }

        private async Task AddRollToHistory(RouletteRollSingle rouletteRoll)
        {
            var currentRollsAtDate = await _dbContext
                .RouletteRollsAtDate.OrderByDescending(x => x.Id)
                .Include(x => x.Rolls)
                .FirstAsync();

            currentRollsAtDate.Rolls.Add(rouletteRoll);

            await _dbContext.RouletteRolls.AddAsync(rouletteRoll);
            await _dbContext.SaveChangesAsync();
        }

        private async Task ModifyBalance()
        {
            _cachedUsers.Clear();

            var allBets = await GetBetsInCurrentRound();

            var betsByUser = new Dictionary<string, List<UserBet>>();

            for (int i = 0; i < allBets.Count; i++)
            {
                var bet = allBets[i];

                if (!betsByUser.ContainsKey(bet.UserId))
                {
                    betsByUser[bet.UserId] = new List<UserBet>();
                }

                var list = betsByUser[bet.UserId];

                list.Add(bet);
            }

            foreach (var kvp in betsByUser)
            {
                var userId = kvp.Key;
                var bets = kvp.Value;

                var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    continue;
                }

                var winnerBets = bets.Where(RouletteUtility.IsWinnerBet).ToList();

                var wonAmountOfBalance = 0;

                for (int i = 0; i < winnerBets.Count; i++)
                {
                    wonAmountOfBalance += RouletteUtility.GetBetProfit(winnerBets[i], true);
                }

                if (wonAmountOfBalance > 0)
                {
                    user.Balance += wonAmountOfBalance;
                    await _dbContext.SaveChangesAsync();
                }

                _cachedUsers.Add(
                    userId,
                    new UserCached
                    {
                        UserId = userId,
                        Balance = user.Balance,
                        WonInLastRound = wonAmountOfBalance,
                    }
                );
            }
        }

        public int GetCurrentRound()
        {
            return _currentRoundId;
        }

        private async Task BroadcastPreRoll()
        {
            var bets = await GetBetsInCurrentRound();

            var response = new PreRollServerMessage
            {
                totalbets = bets.Count,
                inprog = 0,
                sums = GetSums(bets),
            };

            var json = WebSocketController.SerializeJson(response);

            foreach (var socket in WebSocketController.Connections)
            {
                await WebSocketController.SendTextAsync(socket, json);
            }
        }

        private async Task BroadcastRoll(RouletteRollSingle rouletteRoll)
        {
            var lastRoll = MapRoll(rouletteRoll);

            var winnerColorIndex = RouletteUtility.RollNumberToColorIndex(
                rouletteRoll.RolledNumber
            );

            var allBets = await GetBetsInCurrentRound();

            foreach (var bet in allBets)
            {
                var list = BetsByColor[bet.ColorIndex];
                list.Add(bet);
            }

            foreach (var net in NetObjects)
            {
                var colorIndex = RouletteUtility.GetColorIndex(net.lower, net.upper);

                var bets = BetsByColor[colorIndex];

                if (winnerColorIndex == colorIndex)
                {
                    net.swon = bets.Select(x => RouletteUtility.GetBetProfit(x, true)).Sum();
                }
                else
                {
                    net.swon = 0;
                }

                net.samount = RouletteUtility.GetTotalCoinsBet(bets);
            }

            BetsByColor[RouletteUtility.GreenIndex].Clear();
            BetsByColor[RouletteUtility.RedIndex].Clear();
            BetsByColor[RouletteUtility.BlackIndex].Clear();

            foreach (var socket in WebSocketController.Connections)
            {
                await SendRoll(socket, lastRoll);
            }
        }

        private async Task SendRoll(WebSocket socket, HelloServerMessage.RollObject roll)
        {
            var rollResponse = new RollServerMessage
            {
                rollid = roll.rollid,
                roll = roll.roll,
                wobble = LastWobble,
                nets = NetObjects,
                won = 0,
                balance = 0,
                count = CountdownSeconds,
                wait = SpinSeconds,
            };

            var userId = WebSocketController.GetUserId(socket);

            if (_cachedUsers.TryGetValue(userId, out var cachedUser))
            {
                rollResponse.won = cachedUser.WonInLastRound;
                rollResponse.balance = cachedUser.Balance;
            }
            else
            {
                var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);

                if (user != null)
                {
                    rollResponse.balance = user.Balance;
                }
            }

            await WebSocketController.SendJsonObjectAsync(socket, rollResponse);
        }

        private static HelloServerMessage.RollObject MapRoll(RouletteRollSingle rouletteRoll)
        {
            return new HelloServerMessage.RollObject
            {
                roll = rouletteRoll.RolledNumber,
                rollid = rouletteRoll.RoundId,
            };
        }

        private class UserCached
        {
            public string UserId;
            public int Balance;
            public int WonInLastRound;
        }
    }

    public enum RouletteState
    {
        AcceptBets,
        ConfirmBets,
        Spin
    }
}
