namespace Api.Models.Legacy
{
    public sealed class Bank
    {
        public bool success { get; set; }
        public int balance { get; set; }
        public IList<BankItem> items { get; set; }
        public bool fromcache { get; set; }
    }
}
