# Architecture Review Log

Quality assurance activities on `02_domain_model_and_architecture.md` and the findings they produced.
Scope is that document; requirements and implementation reviews sit with their own phase documents.
Finding identifiers are stable and never reused.

---

## 1. Review Activity

### R-3 — Domain model, user story and architecture review

Three techniques applied to v1.0:

1. **Conformance review against requirements baseline v2.0** — every requirement checked for a user
   story, a module or interface, and a traceability entry.
2. **Checklist-based review of the architecture description** — each stated rule checked for whether the
   architecture as specified actually guarantees it, each decision record for whether its claim is true.
3. **Acceptance criteria walkthrough** — each scenario's Given state checked for reachability using only
   operations the requirements permit, since these stories are the basis for the end-to-end tests.

An AI assistant (Claude) was used as an analysis aid. Every finding was confirmed by the reviewer before
being recorded. R-3 is a *technical review* in the sense of IEEE 1028 — documented, checklist-driven,
defect-logged.

Findings `DEF-ARC-01`–`DEF-ARC-23`. Outcome: architecture document v2.1.

**Direction of derivation.** v2.1 is derived from the requirements and the domain, not from the source
code. An architecture reconstructed from an implementation cannot find fault with that implementation,
because it only restates it. Where the code disagrees, the code changes; those discrepancies are in §3
rather than resolved by weakening the architecture. `DEF-ARC-06` shows what the opposite approach costs:
a layer rule was stated, the code did not follow it, and because nothing checked one against the other
the discrepancy reached the delivered system.

**Scope of the rework.** `DEF-ARC-01` to `DEF-ARC-14` were not repaired in place. Once the number of
structural findings was clear the architecture was designed afresh and the document reordered — domain
model, user stories, architecture — so each section derives from the one before it.

---

## 2. Findings

### 2.1 Domain model

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-ARC-01` | The domain model was a solution structure, not a problem-space model: it contained the service, the repository, a map and an optional type. The brief asks for a problem-space diagram, whose purpose is to surface concepts not yet considered — one built from the solution can only show concepts that exist. This is why `DEF-REQ-11`, the overdraft eligibility requirement lost from the brief, went uncaught here. | High | Split in two. §2.1 models the problem space in business terms and names what is deliberately excluded; §2.2 and §2.3 carry stories and structure. |
| `DEF-ARC-02` | The diagram bound the architecture to one language's type system (`long`, `boolean`, `Optional<…>`, getters) while describing responsibilities. | Med | Type-level detail removed; §2.3 states modules, contracts and a class diagram derived from the requirements. |
| `DEF-ARC-03` | Account opening took an account ID as a parameter, contradicting `REQ-021`. | High | `IAccountIdGenerator` added; opening no longer accepts an identity. |
| `DEF-ARC-04` | Five things required by v2.0 had no home: no source of identities (`REQ-021`, `REQ-038`, `REQ-039`); nothing owning the name-matching rule of `REQ-026`; nothing carrying the maximum of `REQ-032` or the integer-only rule of `REQ-034`; no exception for closing a non-empty account (`REQ-027`). Domain exceptions were named in prose but formed no part of the model. | High | All five given a module and a contract in §2.3.3; §2.3.4 lists the exception taxonomy against its requirements. |
| `DEF-ARC-05` | Reports held accounts directly, so a report would reflect later changes rather than the state when generated. | Low | Accepted; relevant only if reports outlive the operation creating them. |

### 2.2 Architecture

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-ARC-06` | A stated layer rule was not guaranteed by the architecture. The document claimed the application layer is independent of storage, but the port contract never said when state must be handed back. A contract permitting an adapter to rely on live references does not deliver that independence. | High | §2.3.3 requires `Save` after **every** state change, so no adapter must return live references. Code conformance: §3. |
| `DEF-ARC-07` | The claim that the port could be swapped for a test double at any time rested on the same unstated obligation. | High | Substitutability now rests on the `Save` obligation and `REQ-023`. |
| `DEF-ARC-08` | The architecture left customer-name matching unowned: the port's query took a bare string, letting each adapter define matching for itself and so permitting the rule to drift out of the domain, contrary to `REQ-026`. | High | `FindByCustomerName` removed entirely; `ReportService` filters `FindAll()` with `Account.IsHeldBy(name)`. ADR 13 records why a value object and a string port method were both rejected. Code conformance: §3. |
| `DEF-ARC-09` | An ADR claimed the chosen integer width prevents overflow on unbounded deposits. Width postpones overflow; `Q-07` sets no upper bound on deposits. | Med | ADR 10 now credits the explicit maximum of `REQ-032`. |
| `DEF-ARC-10` | The in-memory store was called a mock. It is a *fake* — a working implementation on a simplified substrate; a mock asserts on interactions, this asserts nothing. This wording is the origin of the unsupported mock claim in `docs/03`. | Med | Terminology corrected. The distinction matters because `REQ-023` is satisfied by substitutability, not by the store being a mock. |
| `DEF-ARC-11` | The port specified no result ordering while `REQ-030` requires ascending identity order, making ordering a property of whichever store is plugged in. | Med | Ordering moved out of the port into `BalanceSummary.Of`. Code conformance: §3. |
| `DEF-ARC-12` | Six architecture-relevant requirements had no module: `REQ-021` and `REQ-038` named no component, `REQ-023` was never stated as a contract, and `REQ-033`–`REQ-035` were covered only by a remark that the presentation layer converts amounts — specifying neither the accepted form nor forbidding a floating-point intermediate. | High | All six given a module and a contract in §2.3.3. |
| `DEF-ARC-13` | No architecture verification existed, though the brief requires documented SQE action once the architecture is finalised. | High | This log. |
| `DEF-ARC-14` | The architecture was in German while the requirements baseline is English, so following a requirement across documents crossed a language boundary. | Low | v2.1 is in English throughout. |

### 2.3 User stories

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-ARC-15` | `US-01`–`US-03` were invalidated by `REQ-021`, all three passing an ID into account opening. `US-03` no longer described anything a clerk can do: once identities are generated, rejecting a malformed or duplicate one is a property of the generator. | High | All three rewritten; `US-03` repurposed to "Generated account IDs are valid and unique". |
| `DEF-ARC-16` | `US-08` offered an overdraft to "selected customers", contradicting `REQ-037` and `NR-05`. Last trace of the brief's "special customers" wording. | Med | Clause removed; `US-08` now states no eligibility check is applied. |
| `DEF-ARC-17` | `US-09` and `US-10` had preconditions the requirements forbid — accounts at −2500 and −5000 cents with no overdraft limit granted, which `REQ-005` does not permit. As these stories are the basis for the end-to-end tests, the state could not be arranged through the system's own operations. | High | Both now grant a limit before overdrawing; totals recomputed. |
| `DEF-ARC-18` | `US-04`'s acceptance criteria omitted the overdraft limit while its narrative included it. Carried over from `DEF-REQ-09`. | Med | All five fields asserted. |
| `DEF-ARC-19` | `US-05` did not name the exception for closing a non-empty account. | Low | `AccountNotEmptyException` cited. |
| `DEF-ARC-20` | Seven behaviours had no user story: no reopen (`REQ-028`), closed accounts in reports (`REQ-029`), ordering (`REQ-030`), empty report (`REQ-031`), the maximum (`REQ-032`), euro entry with either separator (`REQ-033`, `REQ-035`), identity exhaustion (`REQ-039`). | High | `US-12`–`US-16` added; ordering and closed-account inclusion became criteria of `US-09` and `US-10`. |

### 2.4 Traceability

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-ARC-21` | The matrix covered 20 of 38 requirements and described verification in prose rather than identifying anything. One row claimed verification by a mock-based service test, which does not exist. | High | §2.5 covers all 38 against a user story and a type or interface. Test identifiers are assigned in the test design phase rather than asserted now. |

---

## 3. Conformance observations — deferred to the implementation phase

Discrepancies between the architecture in v2.1 and the committed code. These are not architecture
defects and do not change the architecture: it derives from the requirements, so where the two disagree
the code changes. Recorded here, to be logged as implementation findings when that phase is reviewed.

| Relates to | Observation | Expected resolution |
| :--- | :--- | :--- |
| `DEF-ARC-06` | State changes are never handed back to the store; the system works only because the store returns live references. | Call `Save` after every state change. |
| `DEF-ARC-08` | Customer-name matching sits in the store, via `FindByCustomerName` with `OrdinalIgnoreCase`. | Remove the port method; add `Account.IsHeldBy(name)` and filter in `ReportService`. |
| `DEF-ARC-11` | Query results come back in the store's enumeration order, which is not guaranteed. | Order in `BalanceSummary.Of`. |
| `DEF-ARC-12` | Amount handling works in cents, with no euro form, no separator handling and no stated conversion rule. | Implement `MoneyFormat`. |
| `DEF-ARC-03`, `DEF-ARC-04` | Identity is supplied by the caller; no generator, no `AccountNotEmptyException`, no `Account.IsHeldBy`. | Implement the components in §2.3. |
| ADR 5 | Account operations and reporting live in one `BankingService`. | Split into `BankingService` and `ReportService`. |
| ADR 3, 4 | Both reports compute their own total, with no shared aggregation and no ordering. | Introduce `BalanceSummary` with a pure `Of(accounts)`. |
| ADR 7 | One repository interface serves every caller. | Split into `IAccountReader` and `IAccountWriter`. |
| ADR 9, §2.3.4 | `ExistsById` and `DuplicateAccountIdException` serve a duplicate check that generated identities make impossible. | Remove both. |
| `DEF-ARC-23` | A service test named for checking the store is updated constructs the real in-memory store, which returns the same object it holds — so the assertion passes whether or not state is handed back. This is why `DEF-ARC-06` went undetected. | Rewrite against a recording test double once `DEF-ARC-06` is fixed. |

`DEF-ARC-22` was an eleventh observation and is **resolved**: the system rejected an empty customer name
with no requirement behind it, the reverse of `DEF-REQ-12`. `REQ-013` was extended rather than a new
requirement added, non-emptiness being derived from `Q-10` — an empty name identifies no one and would
aggregate every such account into one customer in the reports of `REQ-008`. No length or character
restriction was added, neither being required.

---

## 4. Outcome

| | v1.0 | v2.1 |
| :--- | :--- | :--- |
| Requirements with a type or interface | 20 of 20 | 38 of 38 |
| Requirements with a user story | 19 of 20 | 34 of 38 (4 structural) |
| User stories | 11 | 16 |
| Diagrams | 1 (solution structure) | 2 (problem space, class diagram) |
| Application services | 1 | 2, mutually independent |
| Ports | 1 | 4 |
| Architecture decisions recorded | 4 | 14 |
| Findings logged | 0 | 23 |

The brief's requirement for documented SQE action on the architecture is satisfied by R-3, with findings
and outcomes rather than an assertion of correctness. Ten conformance observations carry into the
implementation phase (§3). ADR 1 states the abstraction rule applied throughout; two candidate
abstractions were rejected under it — a report interface or hierarchy, and an amount-conversion
interface — while `IAccountIdGenerator` is justified by its second clause, being what makes `US-16`
testable without opening 99 million accounts.
