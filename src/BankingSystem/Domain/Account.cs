namespace BankingSystem.Domain;

/// <summary>An account held by one customer. Enforces every rule on its balance, limit and status.</summary>
/// <remarks>
/// Implements REQ-001, REQ-002, REQ-004, REQ-005, REQ-006, REQ-007, REQ-013, REQ-014, REQ-016, REQ-017,
/// REQ-018, REQ-019, REQ-022, REQ-024, REQ-026, REQ-032, REQ-037.
/// </remarks>
public sealed class Account
{
    private const long MaximumInCents = 1_000_000_000_000;

    public AccountId Id { get; }
    public string CustomerName { get; }
    public AccountStatus Status { get; private set; }
    public long BalanceInCents { get; private set; }
    public long OverdraftLimitInCents { get; private set; }

    public Account(AccountId id, string customerName, long initialBalanceInCents)
    {
        _ = id.Value;

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new InvalidCustomerNameException();
        }

        if (initialBalanceInCents < 0)
        {
            throw new InvalidAmountException("Initial balance cannot be negative.");
        }

        if (initialBalanceInCents > MaximumInCents)
        {
            throw new InvalidAmountException("Initial balance exceeds the maximum balance.");
        }

        Id = id;
        CustomerName = customerName.Trim();
        BalanceInCents = initialBalanceInCents;
        OverdraftLimitInCents = 0;
        Status = AccountStatus.ACTIVE;
    }

    public void Deposit(long amountInCents)
    {
        EnsureActive();
        if (amountInCents <= 0)
        {
            throw new InvalidAmountException("Deposit amount must be greater than zero.");
        }

        // Compared by subtraction, so that no amount can overflow the sum.
        if (amountInCents > MaximumInCents - BalanceInCents)
        {
            throw new InvalidAmountException("Deposit would exceed the maximum balance.");
        }

        BalanceInCents += amountInCents;
    }

    public void Withdraw(long amountInCents)
    {
        EnsureActive();
        if (amountInCents <= 0)
        {
            throw new InvalidAmountException("Withdrawal amount must be greater than zero.");
        }

        if (BalanceInCents < amountInCents - OverdraftLimitInCents)
        {
            throw new InsufficientFundsException(Id);
        }

        BalanceInCents -= amountInCents;
    }

    public void SetOverdraftLimit(long newLimitInCents)
    {
        EnsureActive();
        if (newLimitInCents < 0)
        {
            throw new InvalidAmountException("Overdraft limit cannot be negative.");
        }

        if (newLimitInCents > MaximumInCents)
        {
            throw new InvalidAmountException("Overdraft limit exceeds the maximum limit.");
        }

        if (BalanceInCents < -newLimitInCents)
        {
            throw new InvalidAmountException("Overdraft limit cannot be lower than the current overdraft.");
        }

        OverdraftLimitInCents = newLimitInCents;
    }

    public void Close()
    {
        EnsureActive();
        if (BalanceInCents != 0)
        {
            throw new InvalidOperationException("An account can only be closed with a zero balance.");
        }

        Status = AccountStatus.CLOSED;
    }

    /// <summary>Whether the account belongs to the named customer, ignoring case and surrounding whitespace.</summary>
    public bool IsHeldBy(string customerName)
    {
        ArgumentNullException.ThrowIfNull(customerName);
        return string.Equals(CustomerName, customerName.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private void EnsureActive()
    {
        if (Status == AccountStatus.CLOSED)
        {
            throw new AccountClosedException(Id);
        }
    }
}
