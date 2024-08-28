using Api.Database;
using Api.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public sealed class BalanceTransferService
    {
        public static readonly string PromoDiscriminator = "#promo";

        private readonly CasinoDbContext _dbContext;

        public BalanceTransferService(CasinoDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IList<BalanceTransfer>> GetTransfersOfUser(User user)
        {
            var transfers = await _dbContext
                .BalanceTransfers.Where(x => x.Sender == user.Id || x.Receiver == user.Id)
                .ToListAsync();

            // Dima
            // later this values are sent to client with minor modifications
            // but we dont want to apply changes to db
            // in this case we need to modify state to detached

            foreach (var t in transfers)
            {
                _dbContext.Entry(t).State = EntityState.Detached;
            }

            return transfers;
        }

        public async Task ImmediatelyTransfer(User sender, User receiver, int amount)
        {
            sender.Balance -= amount;
            receiver.Balance += amount;

            await AddEntryWithUsers(sender, receiver, amount);

            await _dbContext.SaveChangesAsync();
        }

        public async Task AddEntryWithUsers(User sender, User receiver, int amount)
        {
            var item = new BalanceTransfer
            {
                Id = await GenerateId(),
                Sender = sender.Id,
                Receiver = receiver.Id,
                Note = "",
                Amount = amount,
                DateTime = DateTime.UtcNow,
            };

            await _dbContext.BalanceTransfers.AddAsync(item);

            await _dbContext.SaveChangesAsync();
        }

        public async Task AddEntryWithPromocode(User receiver, UserPromocode promocode)
        {
            var item = new BalanceTransfer
            {
                Id = await GenerateId(),
                Sender = PromoDiscriminator,
                Receiver = receiver.Id,
                Note = promocode.TextValue,
                Amount = promocode.Amount,
                DateTime = DateTime.UtcNow,
            };

            await _dbContext.BalanceTransfers.AddAsync(item);
        }

        private async Task<int> GenerateId()
        {
            var last = await _dbContext.BalanceTransfers.OrderBy(x => x.Id).LastOrDefaultAsync();

            if (last == null)
            {
                return 0;
            }

            return last.Id + 1;
        }
    }
}
