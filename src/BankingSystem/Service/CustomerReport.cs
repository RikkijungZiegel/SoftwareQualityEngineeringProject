namespace BankingSystem.Service;

/// <summary>The accounts of one customer name and their total.</summary>
/// <remarks>Implements REQ-008, REQ-029, REQ-030.</remarks>
public sealed record CustomerReport(string CustomerName, BalanceSummary Summary);
