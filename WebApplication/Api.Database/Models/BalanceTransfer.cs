using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Database.Models
{
    public sealed class BalanceTransfer
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int Id { get; set; }
        public string Sender { get; set; }
        public string Receiver { get; set; }
        public int Amount { get; set; }
        public string Note { get; set; }
        public DateTime DateTime { get; set; }
    }
}
