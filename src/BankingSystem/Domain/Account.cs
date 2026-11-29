namespace BankingSystem.Domain;

public sealed class Account
{
    public AccountId AccountId { get; }
    public string CustomerName { get; }
    public AccountStatus Status { get; private set; }
    public long BalanceInCents { get; private set; }
    public long OverdraftLimitInCents { get; private set; }

    public Account(AccountId accountId, string customerName, long initialBalanceInCents)
    {
        _ = accountId.Value;

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("Customer name cannot be empty.", nameof(customerName));
        }

        if (initialBalanceInCents < 0)
        {
            throw new InvalidAmountException("Initial balance cannot be negative.");
        }

        AccountId = accountId;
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
            throw new InsufficientFundsException(AccountId);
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
            throw new InsufficientFundsException(AccountId);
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
            throw new AccountClosedException(AccountId);
        }
    }
}
