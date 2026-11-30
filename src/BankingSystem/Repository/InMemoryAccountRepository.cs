using BankingSystem.Domain;

namespace BankingSystem.Repository;

public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly Dictionary<AccountId, Account> _accounts = new();

    public void Save(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        _accounts[account.AccountId] = account;
    }

    public Account? FindById(AccountId accountId) =>
        _accounts.TryGetValue(accountId, out var account) ? account : null;

    public bool ExistsById(AccountId accountId) => _accounts.ContainsKey(accountId);

    public IReadOnlyList<Account> FindByCustomerName(string customerName)
    {
        ArgumentNullException.ThrowIfNull(customerName);
        return Array.AsReadOnly(_accounts.Values
            .Where(account => string.Equals(
                account.CustomerName,
                customerName,
                StringComparison.OrdinalIgnoreCase))
            .ToArray());
    }

    public IReadOnlyList<Account> FindAll() =>
        Array.AsReadOnly(_accounts.Values.ToArray());
}
