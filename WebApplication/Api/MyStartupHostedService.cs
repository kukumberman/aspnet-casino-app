using Api.Models;
using Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace Api
{
    public sealed class MyStartupHostedService : IHostedService
    {
        private readonly IWebHostEnvironment _env;
        private readonly IServiceProvider _serviceProvider;

        private CasinoDbContext _dbContext;

        public MyStartupHostedService(IWebHostEnvironment env, IServiceProvider serviceProvider)
        {
            _env = env;
            _serviceProvider = serviceProvider;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_env.IsDevelopment())
            {
                return;
            }

            using var scope = _serviceProvider.CreateScope();

            _dbContext = scope.ServiceProvider.GetService<CasinoDbContext>()!;

            await AddUsers();

            await _dbContext.SaveChangesAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        private async Task AddUsers()
        {
            var path = Path.Combine(_env.ContentRootPath, "users.json");
            var json = File.ReadAllText(path);

            var staticUsers = JsonUtility.Deserialize<User[]>(json)!;

            var staticUsersWithDiscordId = staticUsers
                .Where(u => u.DiscordId != null)
                .ToDictionary(u => u.DiscordId!, u => u);

            var existingUsers = await _dbContext.Users.ToListAsync();

            var existingUsersMap = existingUsers
                .Where(u => u.DiscordId != null)
                .ToDictionary(u => u.DiscordId!, u => u);

            var usersToCreate = staticUsersWithDiscordId
                .ExceptBy(existingUsersMap.Keys, kvp => kvp.Key)
                .Select(kvp => kvp.Value)
                .ToList();

            foreach (var user in usersToCreate)
            {
                user.Id = Ulid.NewUlid().ToString();

                await _dbContext.Users.AddAsync(user);
            }
        }
    }
}
