using Api.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Database
{
    public sealed class CasinoDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<RouletteRollsAtDate> RouletteRollsAtDate { get; set; }
        public DbSet<RouletteRollSingle> RouletteRolls { get; set; }
        public DbSet<UserBet> UserBets { get; set; }
        public DbSet<UserPromocode> UserPromocodes { get; set; }
        public DbSet<BalanceTransfer> BalanceTransfers { get; set; }

        public CasinoDbContext(DbContextOptions<CasinoDbContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });

            modelBuilder
                .Entity<UserPromocode>()
                .HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(up => up.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
