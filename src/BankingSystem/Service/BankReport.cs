using BankingSystem.Domain;

namespace BankingSystem.Service;

public sealed class BankReport
{
    public IReadOnlyList<Account> Accounts { get; }
    public long TotalBankBalanceInCents { get; }

    public BankReport(IReadOnlyList<Account> accounts)
    {
        ArgumentNullException.ThrowIfNull(accounts);

        Accounts = accounts;
        TotalBankBalanceInCents = accounts.Sum(account => account.BalanceInCents);
    }
}
