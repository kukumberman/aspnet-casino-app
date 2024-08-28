using Api.Database;
using Api.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services
{
    public sealed class PromocodeService
    {
        private readonly CasinoDbContext _dbContext;
        private readonly BalanceTransferService _balanceTransferService;

        public PromocodeService(
            CasinoDbContext dbContext,
            BalanceTransferService balanceTransferService
        )
        {
            _dbContext = dbContext;
            _balanceTransferService = balanceTransferService;
        }

        public bool Prevalidate(string code)
        {
            return code.Length > 8;
        }

        public async Task<bool> IsCodeAlreadyRedeemedByUser(User user)
        {
            var item = await _dbContext.BalanceTransfers.FirstOrDefaultAsync(x =>
                x.Sender == BalanceTransferService.PromoDiscriminator && x.Receiver == user.Id
            );

            return item != null;
        }

        public async Task<UserPromocode?> GetPromocode(string code)
        {
            var promocode = await _dbContext.UserPromocodes.FirstOrDefaultAsync(x =>
                x.TextValue == code
            );

            return promocode;
        }

        public async Task<UserPromocode?> GetPromocodeOfUser(User user)
        {
            var promocode = await _dbContext.UserPromocodes.FirstOrDefaultAsync(x =>
                x.UserId == user.Id
            );

            return promocode;
        }

        public async Task<UserPromocode> AddPromocode(User user, string code, int amount)
        {
            var promocode = new UserPromocode
            {
                Id = Ulid.NewUlid().ToString(),
                TextValue = code,
                UserId = user.Id,
                Amount = amount,
            };

            await _dbContext.UserPromocodes.AddAsync(promocode);

            await _dbContext.SaveChangesAsync();

            return promocode;
        }

        public async Task UpdateExistingCode(UserPromocode promocode, string newValue)
        {
            if (promocode.TextValue == newValue)
            {
                return;
            }

            promocode.TextValue = newValue;

            await _dbContext.SaveChangesAsync();
        }

        public async Task ImmediatelyRedeemCodeByUser(User user, UserPromocode promocode)
        {
            user.Balance += promocode.Amount;

            await _balanceTransferService.AddEntryWithPromocode(user, promocode);

            await _dbContext.SaveChangesAsync();
        }
    }
}
