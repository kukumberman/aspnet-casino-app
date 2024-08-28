using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Database.Models
{
    public sealed class UserBet
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int Id { get; set; }
        public string UserId { get; set; }
        public int RoundId { get; set; }
        public DateTime DateTime { get; set; }
        public int Amount { get; set; }
        public int ColorIndex { get; set; }

        [ForeignKey(nameof(RoundId))]
        public RouletteRollSingle Round { get; set; }
    }
}
