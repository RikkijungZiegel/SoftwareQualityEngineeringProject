namespace BankingSystem.Domain;

/// <summary>Identity of an account: exactly 8 decimal digits, never <c>00000000</c>.</summary>
/// <remarks>Implements REQ-010.</remarks>
public readonly record struct AccountId
{
    private readonly string? _value;

    public string Value => _value ?? throw new InvalidAccountIdException(null);

    public AccountId(string? value)
    {
        if (value is null
            || value.Length != 8
            || value == "00000000"
            || value.Any(character => character < '0' || character > '9'))
        {
            throw new InvalidAccountIdException(value);
        }

        _value = value;
    }

    public override string ToString() => Value;
}
