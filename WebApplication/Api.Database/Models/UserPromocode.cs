using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Database.Models
{
    public sealed class UserPromocode
    {
        public string Id { get; set; }
        public string TextValue { get; set; }
        public int Amount { get; set; }
        public string? UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; }
    }
}
