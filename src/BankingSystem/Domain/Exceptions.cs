namespace BankingSystem.Domain;

/// <summary>Base of every rejection raised by a business rule, one subtype per rule.</summary>
/// <remarks>
/// Implements REQ-010, REQ-013, REQ-014, REQ-015, REQ-016, REQ-017, REQ-018, REQ-019, REQ-020, REQ-022,
/// REQ-027, REQ-028, REQ-032, REQ-039 through its subtypes.
/// </remarks>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }
}

/// <summary>No account exists with the requested identity.</summary>
/// <remarks>Implements REQ-015.</remarks>
public class AccountNotFoundException : DomainException
{
    public AccountNotFoundException(AccountId accountId)
        : base($"Account '{accountId}' was not found.")
    {
    }
}

/// <summary>The operation was addressed to a closed account.</summary>
/// <remarks>Implements REQ-020, REQ-028.</remarks>
public class AccountClosedException : DomainException
{
    public AccountClosedException(AccountId accountId)
        : base($"Account '{accountId}' is closed.")
    {
    }
}

/// <summary>A closure was requested for an account whose balance is not zero.</summary>
/// <remarks>Implements REQ-027.</remarks>
public class AccountNotEmptyException : DomainException
{
    public AccountNotEmptyException(AccountId accountId)
        : base($"Account '{accountId}' can only be closed with a zero balance.")
    {
    }
}

/// <summary>A withdrawal exceeds the balance plus the overdraft limit.</summary>
/// <remarks>Implements REQ-017.</remarks>
public class InsufficientFundsException : DomainException
{
    public InsufficientFundsException(AccountId accountId)
        : base($"Account '{accountId}' has insufficient funds for this operation.")
    {
    }
}

/// <summary>An amount is zero, negative, beyond the maximum, or a limit below the current overdraft.</summary>
/// <remarks>Implements REQ-014, REQ-016, REQ-018, REQ-019, REQ-022, REQ-032.</remarks>
public class InvalidAmountException : DomainException
{
    public InvalidAmountException(string message)
        : base(message)
    {
    }
}

/// <summary>An account identity is malformed.</summary>
/// <remarks>Implements REQ-010.</remarks>
public class InvalidAccountIdException : DomainException
{
    public InvalidAccountIdException(string? value)
        : base($"Account ID '{value}' must contain exactly 8 digits and cannot be '00000000'.")
    {
    }
}

/// <summary>Every valid account identity has been issued.</summary>
/// <remarks>Implements REQ-039.</remarks>
public class AccountIdSpaceExhaustedException : DomainException
{
    public AccountIdSpaceExhaustedException()
        : base("No account ID is available; every valid ID has been issued.")
    {
    }
}

/// <summary>A customer name is empty once trimmed.</summary>
/// <remarks>Implements REQ-013.</remarks>
public class InvalidCustomerNameException : DomainException
{
    public InvalidCustomerNameException()
        : base("Customer name cannot be empty.")
    {
    }
}

public class DuplicateAccountIdException : DomainException
{
    public DuplicateAccountIdException(AccountId accountId)
        : base($"Account ID '{accountId}' is already in use.")
    {
    }
}
