# 4. Implementation Report

**Version v1.1** - the implementation phase: what changed, how the phase was worked, and the quality
actions taken with their results. Built against requirements baseline v2.0, architecture v2.1 and design
v2.0. Which test covers which requirement, and the phase KPIs, are in `04_traceability_matrix.md`.

---

## 4.1 Defects corrected

The architecture was derived from the requirements, not from the code that existed. Where the two
disagreed, the code was changed.

| Earlier behaviour | Now | Test case |
| :--- | :--- | :--- |
| Deposit, withdrawal, limit change and closure never saved the account | Every change is saved | `TC-19` |
| No maximum amount; a large deposit ended in arithmetic overflow | Balance and limit capped, with `InvalidAmountException` | `TC-02`, `TC-04`, `TC-07` |
| The clerk typed the ID of a new account | The system generates it | `TC-16`, `TC-17`, `TC-21` |
| The repository decided which names match; a stray space made a different customer | `Account.IsHeldBy` decides, ignoring case and surrounding spaces | `TC-03`, `TC-18` |
| Reports listed accounts in storage order | Ascending by ID | `TC-11` |
| A report for a blank name was an error | An empty report, total 0 | `TC-31` |
| Closing a non-empty account, an empty name, and a limit below the overdraft raised generic or wrong exceptions | Each raises the exception the design specifies | `TC-03`, `TC-07`, `TC-09` |
| Amounts entered and shown in cents | Euros and cents, for example `25,00` | `TC-13`–`TC-15`, `TC-25` |
| A malformed amount returned the clerk to the menu | The amount is asked for again | `TC-29` |

---

## 4.2 How the phase was worked

Bottom-up, domain to command line, so each part was built on finished ones. Each test case is one commit
holding the test, the code that satisfies it, and its matrix row. Every commit builds and passes its
tests.

**Three traceability links.** Each test method names its catalogue entry, so
`dotnet test --filter "TC=TC-05"` runs that entry. Each type names its requirements in a doc comment, so
`grep -r "REQ-030" src/` finds the code for a requirement. Each commit touching `src/` or `tests/` names
its test case in the subject and ends with three footers, so `git log --grep "REQ-005"` finds every
commit for a requirement:

```
TC-05: withdrawal boundary cases

Requirements: REQ-005, REQ-017
Stories: US-07
Tests: TC-05
```

Other commits use `docs:` or `chore:`. The matrix row names the test case rather than a hash, because a
commit cannot contain its own hash.

**Test first, with one limit.** A test was written and seen to fail before the code satisfying it; where
a type did not yet exist, failing meant not compiling. For 15 of the 31 cases the earlier code was
already correct, or the test only combined finished parts, so nothing could fail first - `TC-01`,
`TC-05`, `TC-06`, `TC-08`, `TC-10`, `TC-12`, `TC-18`, `TC-20`, `TC-22`–`TC-24`, `TC-26`–`TC-28`,
`TC-30`. For those, §4.3.2 is the evidence that the tests can fail at all.

---

## 4.3 Quality actions and results

### 4.3.1 Tests and coverage

| Level | Test methods |
| :--- | :--- |
| Unit, without doubles | 62 |
| Unit, against mocks | 24 |
| Integration | 7 |
| End-to-end | 22 |
| **Total** | **115** |

The 115 methods run as 254 cases. Coverage is **100% line and branch**, against a target of 85% and 80%,
with `Program.cs` excluded as design §3.1.3 specifies. All 38 requirements are met: 36 by test, and
`REQ-025` and `REQ-034` by review of the final code, which contains no customer entity, no deletion, and
no floating-point or decimal type.

### 4.3.2 Deliberate breaks

Coverage shows a line ran, not that a test would notice if it were wrong. One rule at a time was broken
in a throwaway copy and the suite re-run. **All 59 breaks were caught.** Identity 4, opening 6, deposit
6, withdrawal 6, limit 6, closure 4, customer match 2, generator 4, repository 2, summary 2, report 1,
service 5, amounts 8, CLI 3 - for amounts and limits, the rule itself and its boundary on either side.

It found a real gap: `TC-07`'s test for a negative overdraft limit used an account at a zero balance,
where a later check rejects it anyway, so the test still passed with the rule removed. It now also uses
an account in credit.

The breaks were chosen by hand, so this is not an exhaustive mutation run and does not prove no gap
remains.

### 4.3.3 Why coverage alone was not enough

`BankingService` as it stood at `a200d4a` had 100% line coverage, and the module 99.23%, while four of
its operations never saved anything. The tests passed because the in-memory store returns live objects,
so the change was visible without a save. Only a mock can show `Save` was not called. `TC-19` does, and
records the account at the moment of the call, so saving too early fails as well.

### 4.3.4 Coverage gate on every commit

The gate - 85% line, 80% branch - was run on all 66 commits before this report. 54 pass, 10 predate
the test project, and two fail:

| Commit | Line | Branch | Reason |
| :--- | :--- | :--- | :--- |
| `78924ee`, the original CLI | 76.16% | 64.81% | Came with two test cases; the next reaches 88.54% |
| First commit of `TC-25` | 84.92% | 83.07% | Removes the old CLI tests before later commits replace them; the next reaches 94.2% |

The second is a known transient: one commit per test case was worth more than a clean gate at every
point in history. All tests pass on all 56 commits that have any. Commits before `73ac512` had no working
gate, so their figures were measured afterwards with the tool added in a throwaway copy, not enforced at
the time.

### 4.3.5 Faults found in our own checks

- **The documented gate did not gate.** The original command used `coverlet.collector`, which ignores
  thresholds: it succeeded with the threshold set to 100%. `coverlet.msbuild` replaced it in `73ac512`,
  after confirming a threshold of 100% then fails.
- **The per-commit check was flawed.** The script printed the exit code of a different command, so it
  would have reported a pass whatever happened. It was noticed when it reported a pass at 84.92%. The
  whole history was then re-measured with a corrected script; §4.3.4 is that result.

### 4.3.6 Static analysis

Both projects build with `AnalysisMode=Recommended` and warnings as errors, so a finding fails the build.
Two exemptions: `CA1707` in the test project, because the underscores in test names are deliberate, and
`CA1716` on `IAccountIdGenerator.Next()`, because the architecture specifies that name.

---

## 4.4 Findings

**Report totals can overflow - accepted.** Reachable within the system's own limits: the ID space allows
99,999,999 accounts, and at the maximum balance each the total is about 10²⁰ against a `long` ceiling of
9.2 × 10¹⁸. The total overflows from 9,223,373 accounts at the maximum, confirmed by a run. There is
never a wrong total, because `Enumerable.Sum` is checked - but it does end the session, since the CLI
catches only `DomainException`. ADR 10's claim that `REQ-032` prevents overflow holds per account, not
for totals.

**`REQ-038`, "issued sequentially" - ambiguous.** It can mean the generator issues in order, or that the
resulting IDs have no gaps. We read it the first way, so this is not a deviation: a rejected opening uses
up an ID, as with database sequences, and `US-03` describes only successful openings. Same class as the
`Q-01` scope ambiguity (`DEF-REQ-06`).

**`DEF-ARC-05` was accepted on incomplete reasoning.** It was judged low severity because it matters only
if a report outlives the operation that created it. That missed a second consequence: `ReportService`
receives live accounts from `FindAll()` and could change them. Nothing does, and the read/write split
stops it *saving* a change rather than making one. The architecture now says so (`7277188`). A real
guarantee needs reports over snapshots.

---

## 4.5 Deviations

| Deviation | Reason |
| :--- | :--- |
| `TC-22` is one long test | One behaviour per method is a unit-test rule; here the behaviour is the sequence itself, which cannot be split without losing what it verifies |
| `TC-25` has two commits | The second covers input ending part way through a dialogue, a gap found in the coverage review after `TC-30` |
| Two `chore:` commits carry no footers (`f526d3b`, `73ac512`) | They set up analysis and the coverage gate, and implement no requirement |
| 115 test methods, against design §3.3.2's estimate of about 60 | Each rejection and each operation has its own method, so a failure names the rule that broke |
| `BankingCli` at 100%, against design §3.1.3's expected 70% | Input and output are injected, so every path of the console loop can be scripted |

## 4.6 Changes to earlier documents

| Document | Change |
| :--- | :--- |
| Architecture §2.3.3, ADR 7 | What the read/write split guarantees (§4.4) |
| Architecture §2.3.4 | `REQ-016` added to `InvalidAmountException` |
| Design §3.1.3, §3.1.4 | The `CA1707` exemption; a coverage command that enforces its thresholds |
| Design §3.2.2, §3.3.1 | Amounts too large to represent are rejected as malformed |
| Design §3.3.2 | `TC-31` added, because `ReportService` had no test case of its own |
| README | Amount format, generated account IDs, the gate command |