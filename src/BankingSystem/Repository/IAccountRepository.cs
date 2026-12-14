namespace BankingSystem.Repository;

/// <summary>Read and write access to the stored accounts, for callers that need both.</summary>
/// <remarks>Implements REQ-023.</remarks>
public interface IAccountRepository : IAccountReader, IAccountWriter;
