namespace BankingSystem.Domain;

/// <summary>Whether an account accepts operations. <c>CLOSED</c> is terminal.</summary>
/// <remarks>Implements REQ-004.</remarks>
public enum AccountStatus
{
    ACTIVE,
    CLOSED
}
