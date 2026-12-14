namespace BankingSystem.Domain;

/// <summary>An account held by one customer. Enforces every rule on its balance, limit and status.</summary>
/// <remarks>Implements REQ-001, REQ-002, REQ-018, REQ-032.</remarks>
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
            throw new ArgumentException("Customer name cannot be empty.", nameof(customerName));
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
        CustomerName = customerName;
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

        BalanceInCents = checked(BalanceInCents + amountInCents);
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

        if (BalanceInCents < -newLimitInCents)
        {
            throw new InsufficientFundsException(Id);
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

    private void EnsureActive()
    {
        if (Status == AccountStatus.CLOSED)
        {
            throw new AccountClosedException(Id);
        }
    }
}
