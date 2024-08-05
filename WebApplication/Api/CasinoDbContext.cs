using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api
{
    public sealed class CasinoDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }

        public CasinoDbContext(DbContextOptions<CasinoDbContext> options)
            : base(options) { }
    }
}
