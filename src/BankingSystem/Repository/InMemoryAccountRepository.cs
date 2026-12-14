using BankingSystem.Domain;

namespace BankingSystem.Repository;

/// <summary>Holds the accounts in memory for the duration of a run.</summary>
/// <remarks>Implements REQ-011, REQ-023, REQ-029.</remarks>
public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly Dictionary<AccountId, Account> _accounts = new();

    public void Save(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        _accounts[account.Id] = account;
    }

    public Account? FindById(AccountId id) =>
        _accounts.TryGetValue(id, out var account) ? account : null;

    public IReadOnlyList<Account> FindAll() =>
        Array.AsReadOnly(_accounts.Values.ToArray());
}
