namespace BankingSystem.Domain;

public class AccountNotFoundException : Exception
{
    public AccountNotFoundException(AccountId accountId)
        : base($"Account '{accountId}' was not found.")
    {
    }
}

public class AccountClosedException : Exception
{
    public AccountClosedException(AccountId accountId)
        : base($"Account '{accountId}' is closed.")
    {
    }
}

public class InsufficientFundsException : Exception
{
    public InsufficientFundsException(AccountId accountId)
        : base($"Account '{accountId}' has insufficient funds for this operation.")
    {
    }
}

public class InvalidAmountException : Exception
{
    public InvalidAmountException(string message)
        : base(message)
    {
    }
}

public class InvalidAccountIdException : Exception
{
    public InvalidAccountIdException(string? value)
        : base($"Account ID '{value}' must contain exactly 8 digits and cannot be '00000000'.")
    {
    }
}

public class DuplicateAccountIdException : Exception
{
    public DuplicateAccountIdException(AccountId accountId)
        : base($"Account ID '{accountId}' is already in use.")
    {
    }
}
