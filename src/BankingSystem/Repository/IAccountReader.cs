using BankingSystem.Domain;

namespace BankingSystem.Repository;

/// <summary>Read access to the stored accounts, for callers that must not change any.</summary>
/// <remarks>Implements REQ-023, REQ-029.</remarks>
public interface IAccountReader
{
    /// <summary>The account with that identity, or <c>null</c> when there is none.</summary>
    Account? FindById(AccountId id);

    /// <summary>Every account the bank holds, closed ones included, in no particular order.</summary>
    IReadOnlyList<Account> FindAll();
}
