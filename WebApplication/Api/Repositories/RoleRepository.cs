using System.Data;
using Api.Database;
using Api.Database.Models;
using Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace Api.Repositories
{
    public sealed class RoleRepository
    {
        public const string User = "User";
        public const string Admin = "Admin";

        private readonly CasinoDbContext _dbContext;

        public RoleRepository(CasinoDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public static Role CreateRole(string roleName)
        {
            var role = new Role();
            role.Name = roleName;
            role.NormalizedName = roleName.ToUpper();
            role.Id = UnpackRoleId(role.Name);

            return role;
        }

        public static string UnpackRoleId(string roleName)
        {
            var normalizedName = roleName.ToUpper();
            var hashCode = HashUtility.GetDeterministicHashCode(normalizedName);
            var random = new Random(hashCode);
            var bytes = new byte[16];
            random.NextBytes(bytes);
            return new Guid(bytes).ToString();
        }

        public async Task<Role?> AddRole(string roleName)
        {
            var existingRole = await GetRoleAsync(roleName);

            if (existingRole != null)
            {
                return null;
            }

            var role = CreateRole(roleName);

            await _dbContext.Roles.AddAsync(role);
            await _dbContext.SaveChangesAsync();

            return role;
        }

        public async Task<bool> RoleExistsAsync(string roleName)
        {
            var role = await GetRoleAsync(roleName);

            return role != null;
        }

        public async Task<Role?> GetRoleAsync(string roleName)
        {
            var id = UnpackRoleId(roleName);

            var role = await _dbContext.Roles.FirstOrDefaultAsync(x => x.Id == id);

            return role;
        }

        public async Task<IList<string>> GetUserRolesAsync(User user)
        {
            var roles = await _dbContext
                .UserRoles.Where(x => x.UserId == user.Id)
                .Include(x => x.Role)
                .Select(x => x.Role.Name)
                .ToListAsync();

            return roles;
        }

        public async Task<bool> AssignRoleAsync(User user, string roleName)
        {
            var role = await GetRoleAsync(roleName);

            if (role == null)
            {
                return false;
            }

            var existingRole = await _dbContext
                .UserRoles.Where(x => x.UserId == user.Id)
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Role.Id == role.Id);

            if (existingRole == null)
            {
                var userRole = new UserRole { UserId = user.Id, Role = role, };

                await _dbContext.UserRoles.AddAsync(userRole);
                await _dbContext.SaveChangesAsync();

                return true;
            }

            return false;
        }

        public Task<bool> AssignDefaultRoleAsync(User user)
        {
            return AssignRoleAsync(user, User);
        }
    }
}
