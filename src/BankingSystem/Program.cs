using BankingSystem.Cli;
using BankingSystem.Repository;
using BankingSystem.Service;

var repository = new InMemoryAccountRepository();
var bankingService = new BankingService(repository, new SequentialAccountIdGenerator());
var reportService = new ReportService(repository);
var cli = new BankingCli(bankingService, reportService, Console.In, Console.Out);
cli.Run();
