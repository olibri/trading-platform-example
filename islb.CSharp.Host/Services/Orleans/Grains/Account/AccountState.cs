using Domain;

namespace islb.CSharp.Host.Services.Orleans.Grains.Account;

public sealed class AccountState : Domain.Account.IUserAccountState
{
    public override string ToString()
    {
        return $"AccountId: {Account.Id}";
    }

    public Domain.Account.AccountEntity Account { get; set; }
    public List<Domain.Account.InternalOrder> Orders { get; set; } = new();

    public LinkedList<Domain.Log> Logs { get; set; } = new();

    public class UserAccountState : Domain.Account.IAccountSettings
    {
        public Dictionary<Tuple<string, Domain.Market.MarketType>, decimal> Actives { get; set; } = new();
        public uint ActivesValidOn { get; set; }
        public Dictionary<string, uint> MarginActives { get; set; } = new();
    }

    public Domain.Account.IAccountSettings Settings { get; set; } = new UserAccountState();
    public Risks.MarketRisks MarketRisks { get; set; }
}