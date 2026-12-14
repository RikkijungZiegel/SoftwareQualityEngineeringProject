# 2. Domain Model, User Stories & Architecture

**Version v2.1** - derived from requirements baseline v2.0 (`docs/01_requirements/`), not from the
existing code. Where the implementation disagrees with §2.3, the implementation is what changes; those
discrepancies are listed in §3 of `02_architecture_review.md`. Each section derives from the one before
it. Diagrams are Mermaid so GitHub renders them inline.

---

## 2.1 Domain Model - Problem Space

The banking domain itself, independent of any solution.

```mermaid
classDiagram
    direction TB

    class BankClerk {
        <<actor>>
    }
    class Bank {
        total holdings
    }
    class Customer {
        name
    }
    class Account {
        account number
        balance
        status
    }
    class OverdraftAgreement {
        agreed limit
    }
    class Transaction {
        <<not retained>>
        kind
        amount
    }
    class AccountStatus {
        <<enumeration>>
        ACTIVE
        CLOSED
    }
    class CustomerReport {
        per-account balances
        total
    }
    class BankReport {
        all accounts
        total holdings
    }

    BankClerk ..> Account : opens, closes, books on
    BankClerk ..> CustomerReport : requests
    BankClerk ..> BankReport : requests
    Bank "1" o-- "0..*" Account : holds
    Customer "1" -- "0..*" Account : holds
    Account "1" -- "0..1" OverdraftAgreement : may have
    Account --> AccountStatus : has
    Transaction ..> Account : changes the balance of
    CustomerReport ..> Customer : summarises the accounts of
    BankReport ..> Bank : summarises
```

Four of these need a word of explanation. A **Customer** is identified by nothing but the name on the
account, so the bank keeps no customer record (`Q-10`, `REQ-025`). An **Overdraft Agreement** is
negotiated between customer and bank outside the system, which is why no eligibility is modelled
(`Q-02`, `NR-05`). A **Transaction** exists in the domain but only its effect on the balance is kept
(`NR-01`). The **Bank Clerk** is the only actor; the system has no other user (`ASM-01`).

Deliberately absent, so that the absence reads as a decision: transaction history, transfers, interest
and fees, customer identity beyond a name, overdraft eligibility, and currency - `NR-01` to `NR-06`,
with the homonym consequence accepted as `RISK-01`.

---

## 2.2 User Stories & Acceptance Criteria

Sixteen stories covering the baseline, and the basis for the end-to-end tests over the CLI (`REQ-012`).
Amounts are written as the clerk enters them.

### `US-01`: Open an account with no initial balance (`REQ-001`, `REQ-013`, `REQ-021`)
As a bank clerk I want to open an account with a balance of €0.00.

* **Given** the system is running
* **When** I open an account for `"Max Mustermann"` with an initial balance of `0,00`
* **Then** the system assigns an account ID and stores the account with status `ACTIVE`, balance €0.00
  and overdraft limit €0.00, reporting the assigned ID back to me.

### `US-02`: Open an account with an initial balance (`REQ-002`, `REQ-013`, `REQ-018`, `REQ-021`)
As a bank clerk I want the customer's first deposit booked as the account is created.

* **Given** the system is running
* **When** I open an account for `"Max Mustermann"` with an initial balance of `150,00`
* **Then** the account is stored `ACTIVE` with a balance of €150.00
* **And** a negative initial balance (`-1,00`) is rejected with `InvalidAmountException`, creating no
  account.

### `US-03`: Generated account IDs are valid and unique (`REQ-010`, `REQ-021`, `REQ-038`)
As a bank clerk I want IDs assigned automatically, so I cannot mistype one and accounts cannot collide.

* **Given** no account exists yet
* **When** I open three accounts in succession
* **Then** their IDs are `00000001`, `00000002` and `00000003`
* **And** every ID is exactly 8 digits, never `00000000`, and IDs strictly increase.

### `US-04`: Retrieve account details (`REQ-003`, `REQ-015`)
As a bank clerk I want to see an account's ID, customer name, status, overdraft limit and balance.

* **Given** account `00000001` belongs to `"Max Mustermann"` with a balance of €250.00 and an overdraft
  limit of €100.00
* **When** I request its details
* **Then** I receive all five fields
* **And** a non-existent ID (`99999999`) raises `AccountNotFoundException`.

### `US-05`: Close an account (`REQ-004`, `REQ-020`, `REQ-027`)
As a bank clerk I want to close an empty account so it is permanently blocked from further bookings.

* **Given** the active account `00000001` has a balance of €0.00
* **When** I close it
* **Then** its status becomes `CLOSED`, and any further deposit, withdrawal, overdraft change or repeat
  closure is rejected with `AccountClosedException`
* **And** closing at a non-zero balance (€5.00, or −€5.00 under an overdraft agreement) is rejected with
  `AccountNotEmptyException`, leaving the status unchanged.

### `US-06`: Deposit money (`REQ-006`, `REQ-014`, `REQ-020`, `REQ-022`)
As a bank clerk I want to deposit a positive amount into an active account.

* **Given** the active account `00000001` has a balance of €100.00
* **When** I deposit `50,25`
* **Then** the balance is €150.25
* **And** `0,00` and `-5,00` are rejected with `InvalidAmountException`, leaving the balance unchanged.

### `US-07`: Withdraw money (`REQ-005`, `REQ-014`, `REQ-017`, `REQ-020`, `REQ-022`)
As a bank clerk I want to pay out cash within the customer's available funds, overdraft included.

* **Given** the active account `00000001` has a balance of €100.00 and an overdraft limit of €0.00
* **When** I withdraw `40,00`
* **Then** the balance is €60.00
* **And** €100.01 is rejected with `InsufficientFundsException`, and `0,00` and `-2,00` with
  `InvalidAmountException`, in each case leaving the balance unchanged.

### `US-08`: Grant and adjust an overdraft limit (`REQ-007`, `REQ-016`, `REQ-019`, `REQ-037`)
As a bank clerk I want to set or change the overdraft limit on an individual account.

* **Given** the active account `00000001` has a balance of €0.00
* **When** I set an overdraft limit of `500,00` and withdraw `300,00`
* **Then** the withdrawal succeeds and the balance is −€300.00
* **And** reducing the limit to €200.00 at that balance is rejected, as is a negative limit (`-1,00`)
* **And** no eligibility check is applied: any active account may be granted a limit.

### `US-09`: Report for one customer (`REQ-008`, `REQ-013`, `REQ-024`, `REQ-029`, `REQ-030`)
As a bank clerk I want one customer's accounts and their total in a single report.

* **Given** `"Max Mustermann"` holds account `00000002` at €100.00, and account `00000001` granted an
  overdraft limit of €50.00 and then overdrawn to −€25.00
* **When** I generate the customer report for `"Max Mustermann"`
* **Then** both accounts are listed with their balances, ordered `00000001` then `00000002`, with a
  total of €75.00
* **And** the same report is returned for `"max mustermann"` and `" Max Mustermann "`
* **And** closed accounts of that customer appear with status `CLOSED`.

### `US-10`: Report for the whole bank (`REQ-009`, `REQ-029`, `REQ-030`)
As a bank clerk I want to check the bank's total holdings.

* **Given** the bank holds accounts at €100.00 and €200.00, and a third granted an overdraft limit of
  €100.00 and then overdrawn to −€50.00
* **When** I generate the bank report
* **Then** all three are listed in ascending ID order with a total of €250.00
* **And** closed accounts appear with status `CLOSED`.

### `US-11`: Operate the system through the CLI (`REQ-012`)
As a bank clerk I want every function available from an interactive console menu.

* **Given** the CLI has started
* **When** I select an action, enter the parameters it asks for, and then quit
* **Then** the system performs the action, shows the result or a readable error, and exits cleanly.

### `US-12`: A closed account cannot be reopened (`REQ-028`)
As a bank clerk I want closure to be final.

* **Given** account `00000001` has status `CLOSED`
* **When** I review the available operations
* **Then** none returns it to `ACTIVE`, and every state-changing operation is rejected with
  `AccountClosedException`.

### `US-13`: Report for a customer with no accounts (`REQ-031`)
As a bank clerk I want "no accounts" to be distinguishable from a system error.

* **Given** no account is assigned to `"Erika Musterfrau"`
* **When** I generate her customer report
* **Then** I receive an empty report with a total of €0.00 and no error.

### `US-14`: Amounts beyond the maximum are rejected (`REQ-032`)
As a bank clerk I want implausibly large amounts refused.

* **Given** the active account `00000001` has a balance of €0.00
* **When** I attempt a deposit taking it beyond €10,000,000,000.00
* **Then** it is rejected with `InvalidAmountException`, leaving the balance unchanged
* **And** the same maximum applies to the overdraft limit.

### `US-15`: Enter and read amounts in euros and cents (`REQ-033`, `REQ-034`, `REQ-035`)
As a bank clerk I want to type amounts as they appear on a statement.

* **Given** the CLI is prompting for an amount
* **When** I enter `25,00` or `25.00`
* **Then** both are accepted as €25.00 and displayed as `25,00`
* **And** `25`, `25,5`, `25,555` and `abc` are rejected as malformed, with no conversion attempted
* **And** no floating-point or decimal type holds the amount at any point.

### `US-16`: The account ID space can be exhausted (`REQ-039`)
As a bank clerk I want a clear error rather than an invalid or duplicate ID.

* **Given** the generator has issued `99999999`
* **When** I attempt to open another account
* **Then** it is rejected with `AccountIdSpaceExhaustedException` and no account is created.

---

## 2.3 Architecture

Four modules, dependencies pointing inward or at an interface. The domain depends on nothing.

### 2.3.1 Class diagram

```mermaid
classDiagram
    direction TB

    class BankingCli {
        +Run() void
    }
    class MoneyFormat {
        <<static>>
        +TryParseCents(string input, out long cents) bool
        +Format(long cents) string
    }
    class BankingService {
        +OpenAccount(string customerName, long initialBalanceInCents) AccountId
        +GetAccountDetails(AccountId id) Account
        +CloseAccount(AccountId id) void
        +Deposit(AccountId id, long amountInCents) void
        +Withdraw(AccountId id, long amountInCents) void
        +SetOverdraftLimit(AccountId id, long newLimitInCents) void
    }
    class ReportService {
        +GenerateCustomerReport(string customerName) CustomerReport
        +GenerateBankReport() BankReport
    }
    class BalanceSummary {
        <<record>>
        +Accounts IReadOnlyList~Account~
        +TotalInCents long
        +Of(IEnumerable~Account~ accounts)$ BalanceSummary
    }
    class CustomerReport {
        <<record>>
        +CustomerName string
        +Summary BalanceSummary
    }
    class BankReport {
        <<record>>
        +Summary BalanceSummary
    }
    class IAccountReader {
        <<interface>>
        +FindById(AccountId id) Account
        +FindAll() IReadOnlyList~Account~
    }
    class IAccountWriter {
        <<interface>>
        +Save(Account account) void
    }
    class IAccountRepository {
        <<interface>>
    }
    class IAccountIdGenerator {
        <<interface>>
        +Next() AccountId
    }
    class Account {
        +Id AccountId
        +CustomerName string
        +Status AccountStatus
        +BalanceInCents long
        +OverdraftLimitInCents long
        +Deposit(long amountInCents) void
        +Withdraw(long amountInCents) void
        +SetOverdraftLimit(long newLimitInCents) void
        +Close() void
        +IsHeldBy(string customerName) bool
    }
    class AccountId {
        <<value object>>
        +Value string
    }
    class AccountStatus {
        <<enumeration>>
        ACTIVE
        CLOSED
    }
    class DomainException {
        <<abstract>>
    }
    class InMemoryAccountRepository
    class SequentialAccountIdGenerator

    BankingCli --> BankingService : uses
    BankingCli --> ReportService : uses
    BankingCli ..> MoneyFormat : converts with
    BankingService --> IAccountRepository : uses
    BankingService --> IAccountIdGenerator : uses
    ReportService --> IAccountReader : reads through
    ReportService ..> CustomerReport : builds
    ReportService ..> BankReport : builds
    CustomerReport *-- BalanceSummary
    BankReport *-- BalanceSummary
    BalanceSummary o-- Account
    IAccountRepository --|> IAccountReader
    IAccountRepository --|> IAccountWriter
    InMemoryAccountRepository ..|> IAccountRepository
    SequentialAccountIdGenerator ..|> IAccountIdGenerator
    Account *-- AccountId
    Account --> AccountStatus
    Account ..> DomainException : raises
```

`BankingService` and `ReportService` have no knowledge of each other; the CLI composes both.

### 2.3.2 Modules

| Module | Contents | Responsibility |
| :--- | :--- | :--- |
| **Presentation** | `BankingCli`, `MoneyFormat` | Console menu, input, conversion between euros and internal cents, rendering of results and rejections. No business logic, no data access. |
| **Application** | `BankingService`, `ReportService`, `CustomerReport`, `BankReport`, `BalanceSummary` | Orchestrates use cases and assembles reports. Holds no business invariants. |
| **Domain** | `Account`, `AccountId`, `AccountStatus`, `DomainException` hierarchy | Enforces every business invariant. Depends on nothing outside itself. |
| **Adapters** | `InMemoryAccountRepository`, `SequentialAccountIdGenerator` | Satisfy the ports. Hold no business rules. |

### 2.3.3 Interfaces

**`IAccountReader` / `IAccountWriter` / `IAccountRepository`** (`REQ-023`). Split read from write because
`ReportService` needs strictly less than `BankingService`. Without `Save` it cannot persist a change, which
the compiler enforces. The split does not prevent mutation: `FindAll()` returns live entities, so leaving
them unchanged remains a convention.

| Operation | Contract |
| :--- | :--- |
| `FindById(id)` | The account with that identity, or `null`. `REQ-015`'s `AccountNotFoundException` is raised by the application module, so a stub need only return `null` to exercise the not-found path. |
| `FindAll()` | Every account the bank holds, closed ones included (`REQ-029`). |
| `Save(account)` | Records an account's current state, new or changed. Called after **every** state change, so no adapter must return live references to behave correctly. |

Storage operations only: opening, closing and changing a limit are domain operations, saved afterwards.
No deletion operation, so permanent retention of closed accounts is enforced by the contract
(`REQ-004`, `REQ-010`).

Two things are deliberately **not** in this contract. Ordering is applied by `BalanceSummary.Of`
(`REQ-030`). Selecting one customer's accounts is done by `ReportService` filtering `FindAll()` with
`Account.IsHeldBy(name)`, which trims and ignores case (`REQ-024`, `REQ-026`). Keeping both out of the
port means no adapter can define them for itself - the defect recorded as `DEF-ARC-08`.

**`IAccountIdGenerator`** (`REQ-021`). `Next()` yields the next identity, issued by increment from
`00000001` (`REQ-038`) and always satisfying `REQ-010`. Identities strictly increase and are never
released, so none is issued twice. Past `99999999` it raises `AccountIdSpaceExhaustedException`
(`REQ-039`). `SequentialAccountIdGenerator` accepts the identity to start from - a testability
requirement, since otherwise `US-16` could only be reached by opening 99,999,999 accounts.

**Amount conversion** - `MoneyFormat`, static and dependency-free. Accepts euros and cents with exactly
two decimal digits (`REQ-033`), separator `,` or `.` (`REQ-035`), rejecting anything else before
converting; renders cents back in the same form. Integer arithmetic only, so no floating-point or
decimal type ever holds a monetary value (`REQ-034`).

### 2.3.4 Domain exceptions

One per rejection path, so a test can tell which rule fired.

| Exception | Rule | Requirement |
| :--- | :--- | :--- |
| `InvalidAccountIdException` | Identity malformed | `REQ-010` |
| `AccountIdSpaceExhaustedException` | No identity available | `REQ-039` |
| `AccountNotFoundException` | No account with that identity | `REQ-015` |
| `AccountClosedException` | Operation on a closed account | `REQ-020`, `REQ-028` |
| `AccountNotEmptyException` | Closure at a non-zero balance | `REQ-027` |
| `InvalidCustomerNameException` | Customer name empty after trimming | `REQ-013` |
| `InvalidAmountException` | Amount zero, negative, or beyond the maximum | `REQ-014`, `REQ-016`, `REQ-018`, `REQ-019`, `REQ-022`, `REQ-032` |
| `InsufficientFundsException` | Withdrawal beyond balance plus limit | `REQ-017` |

`DuplicateAccountIdException` is absent: with identities from a strictly increasing counter, never
released, a duplicate cannot arise. `ExistsById` is absent from the reader for the same reason - it
served only the duplicate check. Both return if an adapter ever accepts identities from outside.

---

## 2.4 Architecture Decisions

| # | Decision | Rationale |
| :--- | :--- | :--- |
| 1 | **When to abstract:** where the variation has a consumer today, or where it makes an otherwise-untestable requirement testable. Nowhere else. | Applied throughout, so each interface's presence or absence has a stated reason rather than being taste. |
| 2 | **Layering:** four modules, dependencies inward, adapters behind ports. | Keeps the domain free of infrastructure, so invariants test without a double and the application module tests without a store (`REQ-011`, `REQ-023`). |
| 3 | **Reports:** two records sharing one `BalanceSummary`. No `IReport`, no abstract `Report`. | Nothing consumes a report without knowing its kind - the CLI shows a customer name for one and not the other - so an abstraction would have no polymorphic consumer. The two do not differ in structure: both are accounts plus a total, and `REQ-029`/`REQ-030` apply identically. What differs is which accounts are selected, so a hierarchy would abstract the part that does not vary. *Rejected:* one `Report` parameterised by scope - more extensible, but loses the compiler's ability to reject a bank report where a customer report belongs. |
| 4 | **Report assembly:** `BalanceSummary.Of(accounts)` is pure; accounts are passed in. | Ordering, totalling and the empty case then test with no double (`REQ-030`, `REQ-031`). *Note:* `ReportService` itself takes `IAccountReader` rather than accounts - having the CLI fetch would put data access in the presentation module, which decision 2 forbids. The purity that matters is in the assembly. |
| 5 | **Two application services,** neither referencing the other. | The requirements split cleanly between account operations and reporting, so each has one reason to change. Mutual reference would be a cycle, worse than one class. |
| 6 | **Repository carries storage operations only.** | A `CloseAccount` on the port would move business logic into persistence - the error recorded as `DEF-ARC-08`. The entity enforces the rule; the port records the outcome. |
| 7 | **Interface segregation:** `IAccountReader` and `IAccountWriter`, composed into `IAccountRepository`. | `ReportService` is a concrete client needing strictly less, so this is not speculative, and `ReportService` becomes statically incapable of persisting a change, though not of mutating the live entities `FindAll()` returns. Stopped at two: of the two reads `ReportService` uses only `FindAll()`, so a finer split exists but has no client asking for it. |
| 8 | **Account identity generated by the system,** behind `IAccountIdGenerator`, incrementing from `00000001`. | `REQ-010` makes uniqueness the system's obligation, which it cannot guarantee for a value supplied from outside (`REQ-021`). The port is justified by testability, not algorithm variety - `REQ-038` fixes the algorithm. `US-16` needs exhaustion rejected, and a primed generator tests it in milliseconds instead of 99 million accounts. *Rejected:* generation inside the repository, as a database sequence would do - `Account` requires a valid identity at construction, so the identity must exist before the entity and therefore before `Save`. |
| 9 | **Uniqueness by monotonicity, not by a check.** | Identities strictly increase and are never released (soft delete), so `REQ-038` holds by construction; a defensive `ExistsById` would be unreachable code. Verified by testing that identities strictly increase. *Caveat:* a persistent adapter must seed the counter from the stored maximum, or the guarantee breaks across restarts. |
| 10 | **Integer cents throughout,** with a maximum enforced in `Account`. | Integer arithmetic avoids rounding error (`Q-01`). The maximum of `REQ-032` is what prevents overflow; the integer width alone would only postpone it. |
| 11 | **Amount conversion: `MoneyFormat`, no interface.** | Multi-currency is excluded by `NR-06`, and an interface would not help if it arrived: multi-currency breaks the *domain* - accounts would need a currency and `REQ-008`/`REQ-009` totals would stop meaning anything - while conversion is the part least affected. A pure total function is also the easiest thing here to test. *Extension point if ever needed:* a `Money` type in the domain, not the parsing boundary. |
| 12 | **Account identity as a value object over a digit string,** not a number. | `REQ-010` constrains the digit string, so a number discards what must be checked: `long.TryParse` accepts `1` and `01` as readily as `00000001`, and all three would address one account, which `US-03` forbids. Validating the string first means string validation regardless, and the value object is where it cannot be skipped. Also, an identity and an amount would otherwise both be `long`, leaving `Deposit(long, long)` callable transposed. *Correction:* an earlier version justified this by the loss of leading zeros; that does not hold, since a stored number renders as `00000001` on output. |
| 13 | **Customer name as a plain `string`,** trimmed and checked non-empty at construction; matching via `Account.IsHeldBy(name)`. No customer entity, no name type. | Customers are identified by name alone (`Q-10`, `REQ-013`, `REQ-025`), and `REQ-026` requires the matching rule in the domain, which `IsHeldBy` satisfies by putting it on the entity. *Rejected - a value object:* it would need trimmed case-insensitive equality, and every test double stubbing a lookup would depend on that equality being right; a stub set up with `"Phil S."` silently missing a call with `"phil s."` fails for a reason the output does not explain. *Rejected - a `FindByCustomerName(string)` port method:* C# string equality is ordinal, so the same mismatch returns, and whoever normalises first owns a business rule. Removing the method removes the problem instead of relocating it. *Cost:* reporting filters `FindAll()` in memory, acceptable while `REQ-011` forbids a store; a database adapter would want the filter pushed down. *Accepted consequence:* `RISK-01`. |
| 14 | **Soft delete via `AccountStatus`,** with no deletion operation on the port. | Guarantees identities are never reused (`REQ-010`) and closed accounts stay blocked with no route back (`REQ-004`, `REQ-020`, `REQ-028`). |

---

## 2.5 Requirements Traceability Matrix

Test identifiers are assigned in the test design phase and added here then.

| Requirement | User Story | Type / Interface |
| :--- | :--- | :--- |
| `REQ-001` | `US-01` | `BankingService.OpenAccount` |
| `REQ-002` | `US-02` | `BankingService.OpenAccount` |
| `REQ-003` | `US-04` | `BankingService.GetAccountDetails` |
| `REQ-004` | `US-05` | `Account.Close` |
| `REQ-005` | `US-07` | `Account.Withdraw` |
| `REQ-006` | `US-06` | `Account.Deposit` |
| `REQ-007` | `US-08` | `Account.SetOverdraftLimit` |
| `REQ-008` | `US-09`, `US-13` | `ReportService.GenerateCustomerReport`, `CustomerReport` |
| `REQ-009` | `US-10` | `ReportService.GenerateBankReport`, `BankReport` |
| `REQ-010` | `US-03` | `AccountId` |
| `REQ-011` | - (§2.3.2) | `InMemoryAccountRepository` |
| `REQ-012` | `US-11` | `BankingCli` |
| `REQ-013` | `US-01`, `US-02` | `Account` constructor |
| `REQ-014` | `US-06`, `US-07` | `Account` |
| `REQ-015` | `US-04` | `BankingService` |
| `REQ-016` | `US-08` | `Account.SetOverdraftLimit` |
| `REQ-017` | `US-07` | `Account.Withdraw` |
| `REQ-018` | `US-02` | `Account` constructor |
| `REQ-019` | `US-08` | `Account.SetOverdraftLimit` |
| `REQ-020` | `US-05`, `US-12` | `Account`, `AccountStatus` |
| `REQ-021` | `US-01`, `US-03` | `IAccountIdGenerator` |
| `REQ-022` | `US-06`, `US-07` | `Account` |
| `REQ-023` | - (§2.3.3) | `IAccountReader`, `IAccountWriter` |
| `REQ-024` | `US-09` | `Account.IsHeldBy`, `ReportService` |
| `REQ-025` | - (ADR 13) | `Account` |
| `REQ-026` | `US-09` | `Account.IsHeldBy` |
| `REQ-027` | `US-05` | `Account.Close` |
| `REQ-028` | `US-12` | `Account`, `AccountStatus` |
| `REQ-029` | `US-09`, `US-10` | `IAccountReader.FindAll`, `BalanceSummary` |
| `REQ-030` | `US-09`, `US-10` | `BalanceSummary.Of` |
| `REQ-031` | `US-13` | `ReportService.GenerateCustomerReport` |
| `REQ-032` | `US-14` | `Account` |
| `REQ-033` | `US-15` | `MoneyFormat` |
| `REQ-034` | `US-15` | `MoneyFormat` |
| `REQ-035` | `US-15` | `MoneyFormat` |
| `REQ-037` | `US-08` | `BankingService.SetOverdraftLimit` |
| `REQ-038` | `US-03` | `SequentialAccountIdGenerator` |
| `REQ-039` | `US-16` | `SequentialAccountIdGenerator` |

All 38 requirements have a named type or interface. 34 have a user story; `REQ-011`, `REQ-023`,
`REQ-025` and the structural part of `REQ-010` are architectural constraints rather than observable
behaviour.
