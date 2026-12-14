using System.Globalization;
using BankingSystem.Domain;

namespace BankingSystem.Repository;

/// <summary>Issues identities by increment, from <c>00000001</c> unless primed with another.</summary>
/// <remarks>Implements REQ-021, REQ-038, REQ-039.</remarks>
public sealed class SequentialAccountIdGenerator : IAccountIdGenerator
{
    private const int Last = 99_999_999;

    private int _next;

    public SequentialAccountIdGenerator()
        : this(new AccountId("00000001"))
    {
    }

    public SequentialAccountIdGenerator(AccountId first)
    {
        _next = int.Parse(first.Value, CultureInfo.InvariantCulture);
    }

    public AccountId Next()
    {
        if (_next > Last)
        {
            throw new AccountIdSpaceExhaustedException();
        }

        var id = new AccountId(_next.ToString("D8", CultureInfo.InvariantCulture));
        _next++;
        return id;
    }
}
