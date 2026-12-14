# Design Review Log

Quality assurance on `03_design.md` and the `docs/03_testing_stratetgy.md` it replaces. Finding
identifiers are stable and never reused.

---

## 1. Review Activity

### R-4 - Design and test design review

Three techniques applied to `docs/03_testing_stratetgy.md`: **conformance review** against requirements
baseline v2.0 and architecture v2.1, checking every requirement and story for a test case and every test
case for whether it remains valid; **checklist-based review** of the strategy, checking each claimed
measure against the committed suite and each quality goal for whether it can be measured; and a
**test case walkthrough**, checking each precondition for reachability using only operations the
requirements permit.

An AI assistant (Claude) was used as an analysis aid; every finding was confirmed by the reviewer before
being recorded. R-4 is a *technical review* in the sense of IEEE 1028.

Findings `DEF-DES-01`–`DEF-DES-17`. Outcome: `03_design.md` v2.0.

---

## 2. Findings

### 2.1 Scope and traceability

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-DES-01` | Covered 20 requirements and 11 stories; 18 requirements and 5 stories had no test case. | High | §3.3.2 catalogues 30 cases covering 36 of 38 requirements and all 16 stories; the other two are verified by review (§3.3.3). |
| `DEF-DES-02` | The catalogue existed only on paper: 31 test methods committed, none named for or mapped to `TC-01`–`TC-12`, the IDs appearing nowhere in the code. | High | `[Trait("TC", "TC-nn")]` required on every method, so a case runs by `dotnet test --filter` and the matrix is checkable rather than asserted. |
| `DEF-DES-04` | §3.4.3 claimed all 20 requirements and 11 stories fully verified via identifiers that do not exist in the suite. | High | Claim removed; requirement coverage is a Definition of Done item to measure. |
| `DEF-DES-14` | Equivalence classes covered 6 subjects; 7 were missing - amount maximum, euro parsing and separators, report ordering, empty report, name matching and validity, identity generation and exhaustion, closed accounts in reports. | High | §3.3.1 covers 13 subjects. |
| `DEF-DES-15` | Two identity classes were obsolete: an already-assigned identity is unreachable under monotonic generation, and the set now applies to lookup input rather than creation. | Med | Split into "identity as typed" and "generated sequence". |

### 2.2 Unsupported claims

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-DES-03` | §3.1 and §3.4.1 stated `BankingService` was tested against a mocked repository, verifying call interactions. `Moq` is referenced and used zero times; every service test builds a real `InMemoryAccountRepository`. | High | Claim removed. `TC-19`–`TC-21` specify the mock-based tests that were described; none exists yet. |
| `DEF-DES-05` | §3.1 claimed complete end-to-end verification of every acceptance criterion of `US-01`–`US-11`. Three CLI tests exist; `US-03`, `US-05`, `US-08` have none. | High | Claim removed. `TC-25`–`TC-30` specify six end-to-end cases. |
| `DEF-DES-06` | The integration chain described in §3.1 does not exist; the longest committed chain is three steps and never reaches closure. | Med | Specified as `TC-22`, still to be implemented. |
| `DEF-DES-07` | §3.4.2 asserted a checklist peer review and static code analysis with no artifact, date, participants or tool configuration. Same defect class as the Fagan claim corrected in Phase 1. | High | Peer-review claim replaced by this log; static analysis addressed in §3. |
| `DEF-DES-08` | The Definition of Done was unverifiable: 90% line and 85% branch never measured, `coverlet.collector` referenced but never run, no CI. | High | §3.1.3 sets one solution-wide target with a stated exclusion, enforced by a threshold on the test command rather than asserted. Still unverified until run - §4. |

### 2.3 Invalid test cases

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-DES-09` | `TC-01`–`TC-03` passed an account identity into `openAccount`, which `REQ-021` removed. | High | Rewritten; identity generation is its own case (`TC-16`). |
| `DEF-DES-10` | `TC-03`'s precondition was self-contradictory: one account existing "aktiv & geschlossen". | Med | Removed with the case; duplicate-identity testing is obsolete under ADR 9. |
| `DEF-DES-11` | `TC-10` and `TC-11` placed accounts at a negative balance with no overdraft limit granted, which `REQ-005` forbids - the same defect as `DEF-ARC-17`, inherited from the stories. | High | `TC-23` and `TC-24` grant a limit before overdrawing. |
| `DEF-DES-12` | `TC-12` asserted exit code 0, though nothing in the suite launches a process. | Low | Dropped; `REQ-036` was withdrawn in Phase 1, so console output and exit status form no part of the contract. |
| `DEF-DES-13` | Levels were misassigned: `TC-10`/`TC-11` labelled integration but test a pure function under v2.1, while the committed `BankingServiceTests` build a real repository and are labelled unit. | Med | §3.1.1 defines four levels by what the object collaborates with; every case is assigned accordingly. |
| `DEF-DES-16` | Methods bundle a valid case, several rejections and state checks, so a failure does not identify which case broke. | Low | §3.3.4 requires one behaviour per method, boundary values as `[Theory]` data. |

### 2.4 Raised by this review

| ID | Finding | Sev. | Resolution |
| :--- | :--- | :--- | :--- |
| `DEF-DES-17` | No exception existed for a rejected customer name, though `REQ-013` now requires a non-empty one; the committed code throws a framework `ArgumentException`. Same gap as `DEF-REQ-10`, which introduced `AccountNotEmptyException` for closure. | Med | **Resolved.** `InvalidCustomerNameException` specified in §3.2.1 and added to the architecture's taxonomy in §2.3.4. |

---

## 3. Static analysis

The SDK analyzers already run by default on `net10.0`, so the previous claim was unsupported rather than
false - there was no record of what was configured or found. §3.1.3 now specifies
`AnalysisMode=Recommended` and `TreatWarningsAsErrors=true` in both projects, which turns findings into
build failures.

**Not yet applied; one check is needed first.** Raising the analysis mode on existing code can surface
many findings at once, and with warnings as errors that stops the build. Run `dotnet build` after adding
the properties: if it passes, commit and record the result here. If it floods, keep `AnalysisMode`, drop
`TreatWarningsAsErrors`, amend §3.1.3, and record that instead. Either outcome is a documented measure;
what the previous version lacked was any record at all.

---

## 4. Outcome of R-4

| | previous | v2.0 |
| :--- | :--- | :--- |
| Requirements with a test case | 20 of 20 (of a 20-requirement baseline) | 36 of 38, 2 verified by review |
| Stories with a test case | 11 of 11 (of 11) | 16 of 16 |
| Test cases catalogued | 12 | 30 |
| Equivalence class subjects | 6 | 13 |
| Cases traceable to a test method | 0 | by `Trait`, once implemented |
| Coverage target | 1 figure, unmeasured, no gate | 1 figure, enforced by the test command, one stated exclusion |
| Findings logged | 0 | 17 |

Four unsupported claims are gone - the mocked repository, the complete end-to-end verification, the peer
review, and the full-traceability assertion - each now specified as work to do rather than asserted as
done. No finding remains open.

**Nothing here is verified by execution.** The coverage figures are targets and the suite does not yet
contain the catalogued cases; the .NET SDK was unavailable where this review was carried out, so no test
run supports this document. Running the suite and measuring coverage is the first task of the
implementation phase.
