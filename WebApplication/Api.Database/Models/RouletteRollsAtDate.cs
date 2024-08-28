using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Database.Models
{
    public sealed class RouletteRollsAtDate
    {
        public int Id { get; set; }
        public DateOnly Date { get; set; }
        public string ServerSeed { get; set; }
        public string Lottery { get; set; }
        public List<RouletteRollSingle> Rolls { get; set; }
    }

    public sealed class RouletteRollSingle
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int RoundId { get; set; }
        public int RolledNumber { get; set; }
        public TimeOnly Time { get; set; }

        public int RollId { get; set; }

        [ForeignKey(nameof(RollId))]
        public RouletteRollsAtDate Roll { get; set; }
    }
}
