using Api.Database;
using Api.Database.Models;
using Api.Migrations;
using Api.Models;
using Api.Repositories;
using Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace Api
{
    public sealed class MyStartupHostedService : IHostedService
    {
        private readonly IWebHostEnvironment _env;
        private readonly IServiceProvider _serviceProvider;
        private readonly AppPrivateConfig _appPrivateConfig;

        private CasinoDbContext _dbContext;
        private RoleRepository _roleRepository;

        public MyStartupHostedService(
            IWebHostEnvironment env,
            IServiceProvider serviceProvider,
            AppPrivateConfig appPrivateConfig
        )
        {
            _env = env;
            _serviceProvider = serviceProvider;
            _appPrivateConfig = appPrivateConfig;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_env.IsDevelopment())
            {
                return;
            }

            using var scope = _serviceProvider.CreateScope();

            _dbContext = scope.ServiceProvider.GetRequiredService<CasinoDbContext>();
            _roleRepository = scope.ServiceProvider.GetRequiredService<RoleRepository>();

            await AddRoles();
            await AddUsers();
            await AssignAdminRole();
            await AddPromocodes();

            await _dbContext.SaveChangesAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        private async Task AddRoles()
        {
            var roleNames = new string[]
            {
                //
                RoleRepository.User,
                RoleRepository.Admin,
            };

            foreach (var roleName in roleNames)
            {
                await _roleRepository.AddRole(roleName);
            }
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

                await _roleRepository.AssignDefaultRoleAsync(user);
            }
        }

        private async Task AssignAdminRole()
        {
            var hashSet = new HashSet<string>(_appPrivateConfig.DiscordUserAdminIds);

            var users = await _dbContext.Users.ToListAsync();

            foreach (var user in users)
            {
                if (user.DiscordId == null)
                {
                    continue;
                }

                if (hashSet.Contains(user.DiscordId))
                {
                    await _roleRepository.AssignRoleAsync(user, RoleRepository.Admin);
                }
            }
        }

        private async Task AddPromocodes()
        {
            static bool Parse(string str, out string code, out int amount)
            {
                code = "";
                amount = 0;

                var args = str.Split(":");

                if (args.Length != 2)
                {
                    return false;
                }

                if (!int.TryParse(args[1], out var amountAsNumber))
                {
                    return false;
                }

                if (amountAsNumber <= 0)
                {
                    return false;
                }

                code = args[0];
                amount = amountAsNumber;

                return true;
            }

            if (_appPrivateConfig.Promocodes == null)
            {
                return;
            }

            foreach (var str in _appPrivateConfig.Promocodes)
            {
                if (!Parse(str, out var code, out int amount))
                {
                    continue;
                }

                var existingPromocode = await _dbContext.UserPromocodes.FirstOrDefaultAsync(x =>
                    x.TextValue == code
                );

                if (existingPromocode != null)
                {
                    continue;
                }

                var promocode = new UserPromocode
                {
                    Id = Ulid.NewUlid().ToString(),
                    TextValue = code,
                    UserId = null,
                    Amount = amount,
                };

                await _dbContext.UserPromocodes.AddAsync(promocode);
            }

            await _dbContext.SaveChangesAsync();
        }
    }
}
