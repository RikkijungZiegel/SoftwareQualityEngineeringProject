namespace BankingSystem.Service;

/// <summary>Every account of the bank and the total holdings.</summary>
/// <remarks>Implements REQ-009, REQ-029, REQ-030.</remarks>
public sealed record BankReport(BalanceSummary Summary);
