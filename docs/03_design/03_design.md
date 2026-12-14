# 3. Design & Test Design

**Version v2.0** - derived from requirements baseline v2.0 (`docs/01_requirements/`) and architecture
v2.1 (`docs/02_domain_model_and_architecture/`). Replaces `docs/03_testing_stratetgy.md`.

---

## 3.1 Test Strategy

### 3.1.1 Levels

| Level | Object under test | Technique |
| :--- | :--- | :--- |
| **Unit** | Domain types, `BalanceSummary.Of`, `MoneyFormat`, each adapter alone | Equivalence partitioning, boundary values, branch coverage. No doubles - none of these has a collaborator. |
| **Unit with doubles** | `BankingService`, `ReportService` against stubbed and mocked ports | Interaction verification: `Save` after every state change (`REQ-023`), generator consulted once per account, unknown identity rejected. |
| **Integration** | Services + domain + the real `InMemoryAccountRepository` | Stateful sequences, where a single-operation test cannot show the defect. |
| **End-to-end** | Whole system through `BankingCli` over simulated `stdin`/`stdout` | Acceptance criteria of `US-01`–`US-16`. |

### 3.1.2 Test doubles

Terms follow Meszaros, because the roles are not interchangeable:

- **Fake** - `InMemoryAccountRepository`, for integration and end-to-end tests. Cannot show whether
  `Save` was called, since it returns the object it holds.
- **Mock** - a Moq port, where the assertion is about an *interaction*. The only way to verify
  `REQ-023`.
- **Stub** - a Moq port returning canned values, where the test only needs an answer.

Moq 4.21.0 is already referenced in the test project.

### 3.1.3 Definition of Done

**Requirement coverage, the primary metric.** Every requirement is exercised by at least one test, or
appears in §3.3.3 with a stated reason for being verified otherwise.

**Code coverage: ≥ 85% line and ≥ 80% branch across the solution.** One figure, because the production
code is a single assembly - a per-namespace target would need several test runs or a report generator to
check, while a single threshold is enforced by the test command itself.

Expect the figure to be unevenly earned: the domain, the adapters and `MoneyFormat` should each land near
or above 95%, while `BankingCli` will sit around 70% once its menu, re-prompt and end-of-input paths are
covered. That is the honest ceiling for a console loop, not a shortfall; the overall figure absorbs it.
If the solution figure passes while the CLI is far below 70%, the gate has been met by the easy layers
and the gap review below is what catches it.

Excluded: `Program.cs`, the composition root - three lines of wiring whose only execution path is
launching the process. Marked `[ExcludeFromCodeCoverage]`, so the exclusion is visible in the code rather
than hidden in tool configuration.

Coverage is an **outcome of the test design, not a target**. Tests written to move a percentage execute
lines without asserting anything. The order of work is therefore: derive cases from the requirements, add
boundary cases, measure, then inspect what remains uncovered and either cover it or record why not.

**Static analysis.** The .NET SDK analyzers run by default on `net10.0`. Both projects set
`AnalysisMode=Recommended` and `TreatWarningsAsErrors=true`, so analyzer findings fail the build rather
than scrolling past. The test project alone exempts `CA1707`, because the underscores in test method
names are deliberate.

**Regression.** All tests pass before any merge; no open critical defect.

### 3.1.4 Tooling

xUnit 2.9.3, Moq 4.21.0, coverlet.collector 6.0.4 and coverlet.msbuild 6.0.4. Coverage and gate:

```
dotnet test /p:CollectCoverage=true /p:Threshold=85%2c80 /p:ThresholdType=line%2cbranch
```

coverlet.msbuild enforces the gate; coverlet.collector produces the file the HTML report is built from and
ignores thresholds. They activate on different flags, so never combine `--collect` with
`/p:CollectCoverage` in one invocation.

---

## 3.2 Design

The architecture fixes the types and their contracts. What remains for implementation:

### 3.2.1 Validation order

Where two conditions fail at once the order decides which exception the caller sees, so it is specified
rather than left to whoever writes the method. First failure throws.

| Operation | Checks, in order | Exception |
| :--- | :--- | :--- |
| `new AccountId(value)` | exactly 8 digits; not `00000000` | `InvalidAccountIdException` |
| `new Account(...)` | 1. name non-empty after trimming<br>2. balance ≥ 0<br>3. balance ≤ maximum | 1. `InvalidCustomerNameException`<br>2–3. `InvalidAmountException` |
| `Deposit(amount)` | 1. status `ACTIVE`<br>2. amount > 0<br>3. balance + amount ≤ maximum | 1. `AccountClosedException`<br>2–3. `InvalidAmountException` |
| `Withdraw(amount)` | 1. status `ACTIVE`<br>2. amount > 0<br>3. balance − amount ≥ −limit | 1. `AccountClosedException`<br>2. `InvalidAmountException`<br>3. `InsufficientFundsException` |
| `SetOverdraftLimit(limit)` | 1. status `ACTIVE`<br>2. limit ≥ 0<br>3. limit ≤ maximum<br>4. balance ≥ −limit | 1. `AccountClosedException`<br>2–4. `InvalidAmountException` |
| `Close()` | 1. status `ACTIVE`<br>2. balance = 0 | 1. `AccountClosedException`<br>2. `AccountNotEmptyException` |

Status is checked first everywhere: `REQ-020` requires every operation on a closed account to be
rejected, whatever else is wrong with the request.

### 3.2.2 Algorithms

**`MoneyFormat.TryParseCents`** - integer arithmetic only, so `REQ-034` holds by construction. Trim;
reject unless the input is digits, one separator (`,` or `.`), then exactly two digits; split and parse
each part as an integer; `cents = euros × 100 + fraction`. A leading `-` is accepted so negative amounts
reach the domain and are rejected there with the requirement's exception, rather than being refused as
malformed. Input that matches the format but whose cents do not fit a `long` is rejected as malformed; the
parse, the multiplication and the addition are all guarded, since any of them can overflow. `Format` is integer division and remainder, two decimals, `,` as separator.

**`SequentialAccountIdGenerator.Next()`** - a counter from the value given at construction, defaulting to
1; raises `AccountIdSpaceExhaustedException` past 99,999,999, else returns the counter at 8 digits and
increments. No store lookup: identities strictly increase and are never released (ADR 9).

**`BalanceSummary.Of(accounts)`** - order by identity ascending (`REQ-030`), then sum. Empty input gives
an empty list and a total of 0 (`REQ-031`).

### 3.2.3 CLI and composition

The CLI loops: print menu, read choice, dispatch, print result or message, until quit; end of input is
quit. Every `DomainException` is caught at the dispatch boundary and rendered as one readable line, with
no stack trace. Amounts go through `MoneyFormat.TryParseCents` and re-prompt on failure; identities are
passed to `new AccountId(...)`, so the domain rejects a malformed one, not the CLI.

`Program.Main` is the only place naming concrete adapters: one repository, one generator, the two
services over them, one CLI over both. That is what keeps every other type testable against a double.

### 3.2.4 Per-story implementation map

| Story | Operations | Components |
| :--- | :--- | :--- |
| `US-01`, `US-02` | `OpenAccount` | `BankingService`, `IAccountIdGenerator`, `Account`, `IAccountWriter` |
| `US-03` | `OpenAccount` ×3 | `SequentialAccountIdGenerator`, `AccountId` |
| `US-04` | `GetAccountDetails` | `BankingService`, `IAccountReader`, `BankingCli` |
| `US-05`, `US-12` | `CloseAccount`, then each mutator | `Account.Close`, `AccountStatus` |
| `US-06` | `Deposit` | `Account.Deposit` |
| `US-07` | `Withdraw` | `Account.Withdraw` |
| `US-08` | `SetOverdraftLimit`, `Withdraw` | `Account.SetOverdraftLimit` |
| `US-09`, `US-13` | `GenerateCustomerReport` | `ReportService`, `Account.IsHeldBy`, `BalanceSummary` |
| `US-10` | `GenerateBankReport` | `ReportService`, `FindAll`, `BalanceSummary` |
| `US-11` | all, through the menu | `BankingCli`, `Program` |
| `US-14` | `Deposit`, `SetOverdraftLimit` at the maximum | `Account` |
| `US-15` | amount entry and display | `MoneyFormat`, `BankingCli` |
| `US-16` | `OpenAccount` with the generator exhausted | `SequentialAccountIdGenerator` |

---

## 3.3 Test Design

### 3.3.1 Equivalence classes and boundary values

| Subject | Valid | Invalid | Boundaries |
| :--- | :--- | :--- | :--- |
| **Identity as typed** (`REQ-010`) | 8 digits, not `00000000` | Fewer or more than 8; non-digits; `00000000` | `0000000`, `00000000` invalid; `00000001`, `99999999` valid; `000000000` invalid |
| **Generated sequence** (`REQ-038`, `REQ-039`) | Counter ≤ 99,999,999 | Beyond the space | First call `00000001`; primed at `99999999` valid; next call raises |
| **Customer name** (`REQ-013`, `REQ-026`) | Non-empty after trimming | `null`; `""`; whitespace only | `" "` invalid, `"a"` valid. `"Max Mustermann"`, `"max mustermann"`, `" Max Mustermann "` are one customer; `"MaxMustermann"` is not |
| **Initial balance** (`REQ-002`, `REQ-018`, `REQ-032`) | 0 ≤ cents ≤ max | Negative; above max | `-1` invalid; `0`, `1`, max valid; max + 1 invalid |
| **Transaction amount** (`REQ-006`, `REQ-014`, `REQ-022`) | Strictly positive | 0; negative | `-1`, `0` invalid; `1` valid |
| **Withdrawal against funds** (`REQ-005`, `REQ-017`) | balance − amount ≥ −limit | Below that | Exactly balance + limit valid; one cent beyond invalid |
| **Resulting balance** (`REQ-032`) | ≤ max | Would exceed max | max valid; max + 1 invalid |
| **Overdraft limit** (`REQ-007`, `REQ-016`, `REQ-019`) | ≥ 0, ≤ max, balance ≥ −limit | Negative; above max; below current negative balance | `-1` invalid; `0` at balance 0 valid; `abs(balance)` valid; `abs(balance) − 1` invalid |
| **Closure** (`REQ-004`, `REQ-027`) | `ACTIVE`, balance = 0 | balance ≠ 0; already `CLOSED` | `-1`, `+1` invalid; `0` valid |
| **Status** (`REQ-020`, `REQ-028`) | `ACTIVE` for every mutator | `CLOSED` for any operation | Deposit, withdraw, limit change, repeat closure all rejected |
| **Amount entry** (`REQ-033`, `REQ-035`) | Digits, one separator, two decimals; `,` or `.` | No separator; one or three decimals; non-numeric; empty; well-formed but beyond the range of a `long` | `"25,00"`, `"25.00"`, `"0,00"` valid; `"25"`, `"25,5"`, `"25,555"`, `"abc"` invalid; `"92233720368547758,07"` valid, `"92233720368547758,08"` and `"92233720368547759,00"` invalid |
| **Report content** (`REQ-029`–`REQ-031`) | Any set of accounts | - | Zero → empty, total 0; one; several in ascending order; closed shown with status |
| **Customer selection** (`REQ-008`, `REQ-024`) | Name held by ≥ 1 account | Name held by none | 0, 1, several accounts under one name |

### 3.3.2 Test case catalogue

Each test method carries `[Trait("TC", "TC-nn")]`, so `dotnet test --filter "TC=TC-07"` runs a catalogue
entry and the traceability matrix is mechanically checkable rather than asserted.

| TC | Level | Requirements | Scenario |
| :--- | :--- | :--- | :--- |
| `TC-01` | Unit | `REQ-010` | Identity format across the boundary set |
| `TC-02` | Unit | `REQ-001`, `REQ-002`, `REQ-018`, `REQ-032` | Creation at 0, positive, negative, above maximum |
| `TC-03` | Unit | `REQ-013`, `REQ-024`, `REQ-026` | Name validity; `IsHeldBy` across case and whitespace |
| `TC-04` | Unit | `REQ-006`, `REQ-014`, `REQ-022`, `REQ-032` | Deposit valid, zero, negative, beyond maximum |
| `TC-05` | Unit | `REQ-005`, `REQ-017` | Withdrawal within funds, at the limit, one cent beyond |
| `TC-06` | Unit | `REQ-014`, `REQ-022` | Withdrawal of zero and of a negative amount |
| `TC-07` | Unit | `REQ-007`, `REQ-016`, `REQ-019`, `REQ-032`, `REQ-037` | Limit set, raised, lowered to the floor and below it, negative, above maximum; granted on any active account |
| `TC-08` | Unit | `REQ-004` | Closure at exactly 0 |
| `TC-09` | Unit | `REQ-027` | Closure rejected at positive and negative balance, status unchanged |
| `TC-10` | Unit | `REQ-020`, `REQ-028` | Every mutator and repeat closure rejected on a closed account |
| `TC-11` | Unit | `REQ-030` | Summary orders by identity and totals correctly |
| `TC-12` | Unit | `REQ-031` | Summary of no accounts is empty, total 0 |
| `TC-13` | Unit | `REQ-033`, `REQ-035` | Amount parsed from both separators |
| `TC-14` | Unit | `REQ-033` | Malformed amount rejected across the boundary set |
| `TC-15` | Unit | `REQ-033` | Amounts rendered with two decimals |
| `TC-16` | Unit | `REQ-021`, `REQ-038` | Identities `00000001`–`00000003`, strictly increasing |
| `TC-17` | Unit | `REQ-039` | Generator primed at `99999999` raises on the next call |
| `TC-18` | Unit | `REQ-011`, `REQ-029` | Repository saves, retrieves, reports a missing identity, returns closed accounts |
| `TC-19` | Unit (mock) | `REQ-023` | `Save` called after open, deposit, withdraw, limit change, closure |
| `TC-20` | Unit (mock) | `REQ-003`, `REQ-015` | Details return all five fields; every operation on an unknown identity raises |
| `TC-21` | Unit (mock) | `REQ-021` | Generator consulted exactly once per account opened |
| `TC-22` | Integration | `REQ-004`, `REQ-005`, `REQ-007`, `REQ-016`, `REQ-020`, `REQ-027` | Open → set limit → withdraw → reduction blocked → settle → close → booking blocked |
| `TC-23` | Integration | `REQ-008`, `REQ-024`, `REQ-029`, `REQ-030` | Customer report over the real repository, several accounts, one closed, ordered |
| `TC-24` | Integration | `REQ-009`, `REQ-029`, `REQ-030` | Bank report with the bank total |
| `TC-25` | E2E | `REQ-012` (`US-01`, `US-04`) | Open, display details, quit |
| `TC-26` | E2E | `REQ-012` (`US-06`, `US-07`, `US-09`, `US-10`) | Deposit, withdraw, then both reports |
| `TC-27` | E2E | `REQ-012` (`US-05`, `US-12`) | Close, then a rejected booking renders readably |
| `TC-28` | E2E | `REQ-012` (`US-08`) | Grant a limit and overdraw through the menu |
| `TC-29` | E2E | `REQ-012` (`US-15`) | Both separators accepted; malformed entry re-prompts |
| `TC-30` | E2E | `REQ-012` (`US-13`, `US-16`) | Unknown customer report; exhausted identity space |
| `TC-31` | Unit (mock) | `REQ-008`, `REQ-009`, `REQ-031` | `ReportService` selects one customer's accounts, returns every account for the bank, and an empty report for an unknown name |

Thirty-one cases cover 36 of the 38 requirements. Estimated at roughly 60 test methods, since boundary values
are `[Theory]` data rather than separate methods.

### 3.3.3 Requirements not verified by a test

| Requirement | Verified by |
| :--- | :--- |
| `REQ-025` | Review. No customer entity exists - the absence of a type cannot be asserted at runtime. |
| `REQ-034` | Static analysis and code review of the conversion path, for the same reason. |

`ASM-01` and `ASM-02` are assumptions about the operating environment rather than software behaviour, so
nothing in the system verifies them.

### 3.3.4 Granularity

One behaviour per test method; boundary values as `[Theory]` data rather than several assertions in one
`[Fact]`, so a failure identifies which case broke.
