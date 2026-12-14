using BankingSystem.Cli;
using BankingSystem.Repository;
using BankingSystem.Service;

var repository = new InMemoryAccountRepository();
var bankingService = new BankingService(repository, new SequentialAccountIdGenerator());
var cli = new BankingCli(bankingService, Console.In, Console.Out);
cli.Run();
