using BankingSystem.Domain;

namespace BankingSystem.Service;

public sealed class CustomerReport
{
    public string CustomerName { get; }
    public IReadOnlyList<Account> Accounts { get; }
    public long TotalBalanceInCents { get; }

    public CustomerReport(string customerName, IReadOnlyList<Account> accounts)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        ArgumentNullException.ThrowIfNull(accounts);

        CustomerName = customerName;
        Accounts = accounts;
        TotalBalanceInCents = accounts.Sum(account => account.BalanceInCents);
    }
}
