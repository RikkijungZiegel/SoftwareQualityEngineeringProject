# Banking System

A command-line banking application built with C# and .NET 10. It demonstrates basic account management, banking operations, and reporting using an in-memory repository.

## Features

- Open accounts; the system assigns each a unique, eight-digit account ID.
- View account details and current status.
- Deposit and withdraw amounts entered in euros and cents.
- Configure an overdraft limit for an account.
- Close an account when its balance is zero.
- Generate customer and bank reports with account balances and totals.
- Validate account IDs, amounts, account status, and available funds.

Account data is stored in memory only. All accounts are lost when the application exits.

## Requirements

- .NET 10 SDK

## Run the application

From the repository root, run:

```powershell
dotnet run --project .\src\BankingSystem\BankingSystem.csproj
```

Follow the numbered menu to open or view accounts, make transactions, change overdraft limits, close accounts, or generate reports. The system assigns the account ID when an account is opened. An ID entered to look up an existing account must contain exactly eight digits and cannot be `00000000`. Monetary values are entered in euros and cents with exactly two decimals; for example, `25,00` or `25.00`.

## Run the tests

Run the test suite from the repository root:

```powershell
dotnet test .\BankingSystem.slnx
```

Plain `dotnet test` does not enforce coverage. To fail the run below 85% line or 80% branch coverage:

```powershell
dotnet test .\BankingSystem.slnx /p:CollectCoverage=true /p:Threshold=85%2c80 /p:ThresholdType=line%2cbranch
```

The test project uses xUnit, Moq, and Coverlet.

## View the coverage report locally

1. Run the tests and collect coverage data:

   ```powershell
   dotnet test .\BankingSystem.slnx --collect:"XPlat Code Coverage"
   ```

2. Install ReportGenerator once:

   ```powershell
   dotnet tool install --global dotnet-reportgenerator-globaltool
   ```

3. Generate and open an HTML report from the latest Cobertura report:

   ```powershell
   $coverage = Get-ChildItem .\tests\BankingSystem.Tests\TestResults -Recurse -Filter coverage.cobertura.xml |
     Sort-Object LastWriteTime -Descending |
     Select-Object -First 1 -ExpandProperty FullName

   reportgenerator "-reports:$coverage" "-targetdir:.\artifacts\coverage-report" "-reporttypes:Html"
   Start-Process .\artifacts\coverage-report\index.html
   ```

The report includes overall coverage and details for individual classes. It is generated under `artifacts\coverage-report`.

## Project structure

```text
src/BankingSystem/
  Cli/          Interactive command-line interface
  Domain/       Account model, identifiers, statuses, and domain exceptions
  Repository/   Account repository abstraction and in-memory implementation
  Service/      Banking operations and report generation
tests/
  BankingSystem.Tests/  Unit tests
docs/
  Requirements, architecture, and design documentation
```

## Documentation

- [Requirements](docs/01_requirements/01_requirements_elicitation.md)
- [Domain model and architecture](docs/02_domain_model_and_architecture/02_domain_model_and_architecture.md)
- [Design](docs/03_design/03_design.md)
