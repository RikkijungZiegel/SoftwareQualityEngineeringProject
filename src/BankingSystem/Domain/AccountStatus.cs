namespace BankingSystem.Domain;

/// <summary>Whether an account accepts operations. <c>CLOSED</c> is terminal.</summary>
/// <remarks>Implements REQ-004, REQ-020, REQ-028.</remarks>
public enum AccountStatus
{
    ACTIVE,
    CLOSED
}
