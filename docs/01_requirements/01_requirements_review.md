# Requirements Review Log

This log records the quality assurance activities carried out on the requirements specification
(`docs/01_requirements_elicitation.md`) and the findings they produced. Its scope is the requirements
only. Reviews of the domain model, architecture, design and implementation are documented alongside
their own phase documents.

Finding identifiers (`DEF-REQ-*`) are stable and are never reused.

---

## 1. Review Activities

### R-1 - Requirements elicitation with the Product Owner

Ten open questions arising from the brief were put to the Product Owner and answered (`Q-01`–`Q-10` in
`docs/01`). The answers were incorporated into requirements baseline v1.0 and v1.3. Findings arising
from the analysis of the brief that produced those questions are recorded as `DEF-REQ-01`–`DEF-REQ-05`.

### R-2 - Requirements specification review

Two techniques were applied to requirements baseline v1.3:

1. **Checklist-based review** against the ISO/IEC/IEEE 29148 quality criteria - *unambiguous*,
   *complete*, *consistent*, *verifiable*, *feasible*, *singular* - applied to each requirement in turn.
2. **Specification-to-implementation consistency check.** Each requirement and each documented claim
   was compared against the committed source and test code, in both directions: claims not supported by
   the implementation, and implemented behaviour not covered by any requirement.

An AI assistant (Claude) was used as an analysis aid during R-2. Every finding was reviewed and
confirmed by the reviewer before being recorded here.

Findings: `DEF-REQ-06`–`DEF-REQ-13`. Outcome: requirements baseline v2.0.

**Method classification.** R-2 is a *technical review* in the sense of IEEE 1028 - documented,
checklist-driven and defect-logged. It is not a Fagan inspection: there was no team of inspectors in
assigned roles, no individual preparation phase and no synchronous inspection meeting. Baseline v1.3
described the requirements activity as a Fagan inspection; that description was not supported by any
artifact and has been corrected here.

---

## 2. Findings

### 2.1 From R-1 - analysis of the brief

| ID | Target | Finding | Severity | Action | Result |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `DEF-REQ-01` | `REQ-005`, `REQ-006`, `REQ-014`, `REQ-022` | *"deposit / withdraw money (euros and cents, no negative money)"* left open how an amount of 0 cents is treated and how rounding error is avoided. | High | PO clarification `Q-01`: strict integer arithmetic in cents. Transaction amounts validated as strictly greater than 0. | `REQ-005`, `REQ-006` made precise; `REQ-014`, `REQ-022` added. |
| `DEF-REQ-02` | `REQ-004`, `REQ-020`, `REQ-027`, `REQ-028` | *"close account"* specified neither the treatment of a non-zero balance nor the lifecycle of a closed account. | High | PO clarification `Q-09`: closing permitted only at a balance of 0; account marked `CLOSED` permanently; further operations blocked. | `REQ-004` narrowed to soft-delete; `REQ-020`, `REQ-027`, `REQ-028` added. |
| `DEF-REQ-03` | `REQ-007`, `REQ-016`, `REQ-017`, `REQ-019` | *"overdraft limit may be granted for special customers"* defined neither scope, nor changeability, nor boundary behaviour. | High | PO clarification `Q-02`, `Q-08`: per-account limit, not negative, changeable afterwards; uncovered withdrawals rejected. | `REQ-007` narrowed to per-account; `REQ-016`, `REQ-017`, `REQ-019` added. |
| `DEF-REQ-04` | `REQ-010`, `REQ-013`, `REQ-015` | *"Account ID: 8 digits, not 00000000, unique"* and the customer assignment left edge cases and entity structure open. | Medium | PO clarification `Q-05`, `Q-09`, `Q-10`: identification by customer name; ID unique permanently, including across closed accounts. | `REQ-010`, `REQ-013` made precise; `REQ-015` added. |
| `DEF-REQ-05` | `REQ-011`, `REQ-012`, `REQ-023` | *"no persistency / DB mock"* and *"simple CLI frontend"* were listed only as non-requirements, though both constrain the system. | High | Reclassified as architecture-relevant requirements. | `REQ-011`, `REQ-012` reclassified as A-REQ; `REQ-023` split out. |

### 2.2 From R-2 - specification review

| ID | Target | Finding | Severity | Action | Result |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `DEF-REQ-06` | `Q-01`, `REQ-033`, `REQ-034` | **Ambiguous scope in a clarification.** `Q-01` asked how amounts are *processed*; the answer ("exclusively integers in cents") does not state whether it governs only internal representation and arithmetic, or also the input and display format. `DEF-REQ-01` recorded `Q-01` as having resolved an ambiguity; it resolved the data-type ambiguity and introduced a scope ambiguity. | High | Reading recorded in `Q-18`: `Q-01` governs representation and arithmetic, while the brief's "euros and cents" governs the interface. The two are reconcilable, because decimal input can be converted using integer arithmetic alone. | `REQ-033`, `REQ-035` added for the interface format; `REQ-034` added to make compliance with `Q-01` verifiable. |
| `DEF-REQ-07` | `REQ-005`, `REQ-007`, `REQ-011`, `REQ-013` | **Requirements not singular,** contrary to the compliance claim in v1.3. Each bundled two or more independently testable rules. | Medium | Split, with the original identifier retained on the primary rule. | `REQ-022` split from `REQ-005`/`REQ-006`; `REQ-037` from `REQ-007`; `REQ-023` from `REQ-011`; `REQ-024`, `REQ-025` from `REQ-013`. |
| `DEF-REQ-08` | `REQ-008`, `REQ-012` | **Requirements not verifiable.** `REQ-012` required execution "exclusively by bank staff" and `REQ-008` required the report to be "viewable by the customer". The system has no authentication, authorization or customer-facing path, so neither clause can be tested. | Medium | Clauses removed from the requirements and reclassified as environment assumptions. | `ASM-01`, `ASM-02` created; `REQ-008`, `REQ-012` narrowed to their testable content. |
| `DEF-REQ-09` | `REQ-003` | **Inconsistent field list.** `REQ-003` named four fields, `US-04`'s narrative named five, its acceptance criteria named four, and the implementation displays five. | Medium | Field list unified on five fields, including the overdraft limit. | `REQ-003` rewritten. `US-04` still to be aligned. |
| `DEF-REQ-10` | `REQ-027` | **Missing requirement for an error path.** No requirement named the expected error when closing an account with a non-zero balance, so the implementation raises a framework exception (`InvalidOperationException`) where every comparable rule raises a named domain exception. | Low | Requirement and named exception added. | `REQ-027` added, specifying `AccountNotEmptyException`. |
| `DEF-REQ-11` | `REQ-037`, `NR-05` | **Requirement from the brief lost during elicitation.** The brief grants an overdraft limit to *"special customers"*. No requirement in v1.3 captured eligibility; the phrase survived only as a quotation inside `DEF-REQ-03`. The implementation grants an overdraft on any account, with no notion of eligibility or approval. | Medium | Decided in `Q-25`, derived from the answer to `Q-02`: the negotiation sits outside the system. | `REQ-037` added; `NR-05` records the exclusion explicitly. |
| `DEF-REQ-12` | `REQ-021`, `REQ-026`, `REQ-029`, `REQ-030`, `REQ-031`, `REQ-032` | **Behaviour implemented without a requirement.** Six decisions were present in the implementation with nothing in the baseline behind them, so none could be traced to a test: who assigns the account ID; case-insensitive customer-name matching, implemented inside the persistence adapter; inclusion of closed accounts in reports; report ordering, left undefined and therefore non-deterministic; the result of a report for an unknown customer; and the absence of any upper bound on amounts. | High | Each decided in `Q-11`, `Q-12`, `Q-14`, `Q-15`, `Q-16`, `Q-17` and recorded as a requirement. | `REQ-021`, `REQ-026`, `REQ-029`, `REQ-030`, `REQ-031`, `REQ-032` added. `REQ-021` reverses the implemented behaviour: the account ID is now generated, not supplied. Its consequences for `US-01`–`US-03` and for the service interface are carried into the next phase. |
| `DEF-REQ-13` | `REQ-018`, `DEF-REQ-01` | **Requirement attributed to a source that does not support it.** `DEF-REQ-01` recorded that the clarification to `Q-01` established validation of initial balances as "not negative". The answer to `Q-01` concerns only data type and unit and says nothing about negative initial balances, so `REQ-018` rests on a derivation from the brief ("no negative balance allowed", combined with an opening overdraft limit of 0), not on a PO statement. | Medium | `DEF-REQ-01` corrected to drop the unsupported attribution. | `REQ-018` retained, with its derivation stated in the requirement text. |

---

## 3. Outcome of R-2

| | v1.3 | v2.0 |
| :--- | :--- | :--- |
| Requirements | 20 | 38 |
| Explicit non-requirements | 0 | 8 |
| Environment assumptions | 0 | 2 |
| Accepted risks | 0 | 1 |
| Findings logged | 5 | 13 |

- **Verifiability.** Every requirement in `docs/01` §1.3 is stated so that it can be checked by at least
  one automated test. The two clauses that could not be are no longer requirements.
- **Downstream work created.** The requirements added under `DEF-REQ-07` and `DEF-REQ-12`, together
  with `REQ-021`, `REQ-026`, `REQ-030`, `REQ-032`, `REQ-033`, `REQ-034`, `REQ-035`, `REQ-038` and
  `REQ-039`, are new or changed obligations and are carried into the design and test phases.
