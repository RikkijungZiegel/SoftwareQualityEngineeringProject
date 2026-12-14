using BankingSystem.Domain;

namespace BankingSystem.Service;

/// <summary>A set of accounts in ascending order of identity, with the total of their balances.</summary>
/// <remarks>Implements REQ-029, REQ-030, REQ-031.</remarks>
public sealed record BalanceSummary
{
    public IReadOnlyList<Account> Accounts { get; }
    public long TotalInCents { get; }

    private BalanceSummary(IReadOnlyList<Account> accounts, long totalInCents)
    {
        Accounts = accounts;
        TotalInCents = totalInCents;
    }

    public static BalanceSummary Of(IEnumerable<Account> accounts)
    {
        // Identities are digit strings of one length, so ordinal order is numeric order.
        var ordered = accounts.OrderBy(account => account.Id.Value, StringComparer.Ordinal).ToArray();
        return new BalanceSummary(ordered, ordered.Sum(account => account.BalanceInCents));
    }
}
