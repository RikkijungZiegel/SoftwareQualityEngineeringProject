# 1. Requirements Elicitation & Clarification

**Baseline v2.0** - English migration of baseline v1.3, with the open questions closed, non-singular
requirements split and unverifiable clauses reclassified. The review that produced these changes is
documented separately in `docs/01_requirements_review.md`.

### Legend

| Abbreviation | Meaning                    |
| ------------ | -------------------------- |
| F            | Functional requirement     |
| NF           | Non-functional requirement |
| C            | Constraint                 |
| A-REQ        | Architecture-relevant      |
| NR           | Explicit non-requirement   |
| ASM          | Environment assumption     |

---

## 1.1 PO Clarifications (agreed by email, 11–13 November 2026)

| ID | Open question | PO answer | Affects |
| :--- | :--- | :--- | :--- |
| `Q-01` | In what form and precision are monetary amounts processed? | Amounts are processed exclusively as integers in cents; no floating-point values. | `REQ-005`, `REQ-006`, `REQ-034` |
| `Q-02` | How large is the overdraft limit for special customers? | The limit is negotiated between customer and bank and must be changeable afterwards. | `REQ-007`, `REQ-016`, `REQ-037` |
| `Q-03` | Who may generate the report for a single customer? | The business logic is executed only by bank staff; for staff there are no restrictions. | `ASM-01` |
| `Q-04` | May a customer view their own report? | Yes, a customer may view a generated report, but only bank staff may generate it. | `ASM-02` |
| `Q-05` | What format and validation rules apply to the account ID? | Exactly 8 digits, unique bank-wide, and not `00000000`. | `REQ-010` |
| `Q-06` | Is there a maximum transaction limit per withdrawal? | No separate per-withdrawal limit; the ceiling is the balance plus any overdraft limit. | `REQ-005`, `REQ-017` |
| `Q-07` | Is there a maximum transaction limit per deposit? | No; deposits are possible at any time without an upper bound on the amount. | `REQ-006`, `REQ-032` |
| `Q-08` | Does the overdraft limit apply per account or as a total per customer? | A separate overdraft allowance may be negotiated per account. | `REQ-007`, `REQ-016` |
| `Q-09` | Is a closed account deleted entirely or stored as "closed"? | Accounts are marked closed (`CLOSED`); the account ID stays permanently reserved. | `REQ-004`, `REQ-010`, `REQ-020`, `REQ-028` |
| `Q-10` | Must customers be managed or deletable in the system? | No separate customer entities are required; a customer is identified by the name on the account. | `REQ-013`, `REQ-024`, `REQ-025` |

> **Note on `Q-01`.** The answer settles the data type and unit but not its scope. See `DEF-REQ-06` in
> the review log. The team's reading is recorded in `Q-18`.

---

## 1.2 Team Decisions

The following questions arose during the requirements review. Each was decided by the team and recorded
as a requirement marked **[TEAM DECISION]**.

| ID | Open question | Decision | Rationale | Affects |
| :--- | :--- | :--- | :--- | :--- |
| `Q-11` | Who assigns the 8-digit account ID - the system, or the operator? | The system generates the account ID. The operator does not supply it. | `REQ-010` already makes bank-wide uniqueness the system's obligation, which the system cannot guarantee for a value it merely receives. Generating the ID also removes operator mistyping as a failure mode and matches how accounts are opened in practice. | `REQ-021`, `REQ-038`, `REQ-039` |
| `Q-12` | Are customer names compared case-insensitively? Are they trimmed? | Yes to both. Surrounding whitespace is trimmed and comparison ignores case. The rule belongs to the domain, not to the persistence adapter. | A clerk entering `max mustermann` must find the customer. A trailing space must not split one customer's accounts across two reports. A business rule in an adapter would change behaviour when the adapter is replaced. | `REQ-026` |
| `Q-13` | Two different people share the name "Max Mustermann". Are they one customer? | Yes. This is an accepted limitation, not a defect. | It follows necessarily from `Q-10`: with no customer entity and identification by name alone, homonymous customers are indistinguishable. Resolving it would require customer identifiers, which `Q-10` excludes. | `REQ-013`, `RISK-01` |
| `Q-14` | Do closed accounts appear in the customer and bank reports? | Yes, in both, with their status shown. | Omitting them would lose auditability. Their balance is always 0, so no total is affected. | `REQ-029` |
| `Q-15` | In what order are accounts listed in the reports? | Ascending by account ID, in both reports. | The order was previously undefined, which makes any multi-account end-to-end assertion non-deterministic. A defined order is a precondition for testability. | `REQ-030` |
| `Q-16` | What does a customer report return for a name with no accounts? | An empty report with a total of 0, not an error. | "This customer has no accounts" is a valid result, not a failure. An exception would force the caller to distinguish it from a genuine error. | `REQ-031` |
| `Q-17` | Is there a maximum balance or a maximum overdraft limit? | Yes. Both are capped at 1,000,000,000,000 cents (€10 billion). Operations that would exceed the cap are rejected and leave state unchanged. | `Q-07` places no upper bound on deposits, which makes the arithmetic boundary reachable by specification. An explicit, specified cap is testable; relying on integer overflow as an error path is not. | `REQ-032` |
| `Q-18` | Does the CLI work in cents, or in euros and cents? | The interface works in euros and cents (e.g. `25,00` or `25.00`). Internally every amount remains an integer number of cents, and conversion uses integer arithmetic only. | The brief specifies "euros and cents". Entering `2500` to mean €25.00 and reading back `2500 cents` is a realistic misreading. Integer-only conversion satisfies `Q-01` in full, and makes compliance with it verifiable for the first time. | `REQ-033`, `REQ-034`, `REQ-035` |
| `Q-19` | Is a transaction history or audit trail in scope? | No. | The brief requires balances and reports only, never a history. Recorded explicitly so the absence reads as a decision. | `NR-01` |
| `Q-20` | Are transfers between accounts in scope? | No. | Not in the brief. | `NR-02` |
| `Q-21` | Can a closed account be reopened? | No. Closure is terminal. | Follows from `Q-09`: permanently marked `CLOSED`, ID permanently reserved. Stated as a requirement so it becomes testable. | `REQ-028` |
| `Q-22` | Are interest, fees or charges on overdrawn balances in scope? | No. | Not in the brief. | `NR-03` |
| `Q-23` | Is concurrent or multi-user access in scope? | No. Single-user, single-threaded operation. | The brief specifies a CLI frontend. The in-memory store is not thread-safe, so the limitation is real and is stated rather than left to be discovered. | `NR-04` |
| `Q-24` | Are the CLI's output messages part of the specified contract? | No. Neither the wording nor the structure of console output is specified. | Specifying it would add a message catalogue to maintain for a diagnostic surface that carries no business rule. The consequence is accepted: the end-to-end tests may assert output strings, but such assertions rest on no requirement and are not treated as traceable evidence. | `NR-08` |
| `Q-25` | Who qualifies as a "special customer" eligible for an overdraft, and who authorizes it? | Bank staff may grant an overdraft limit to any active account. Assessing eligibility is a credit process outside this module. | `Q-02` states the limit is negotiated between customer and bank, which places the negotiation outside the system. The brief's phrase "special customers" was never carried into any requirement. See `DEF-REQ-11`. | `REQ-037`, `NR-05` |
| `Q-26` | How are account IDs generated, and what happens when none is available? | By increment, starting at `00000001` and skipping any ID already in use. When all 99,999,999 valid IDs are in use, opening an account is rejected. | Incrementing is deterministic, which keeps both the generator and the tests that exercise it reproducible. | `REQ-038`, `REQ-039` |

---

## 1.3 Final Requirements Baseline

### 1.3.1 Account lifecycle

1. **`REQ-001` (F):** The system shall allow a new account to be opened for a customer with an initial
   balance of 0 cents.

2. **`REQ-002` (F):** The system shall allow a new account to be opened with a freely chosen positive
   initial balance, given as an integer number of cents.

3. **`REQ-003` (F):** The system shall return, on request, the full details of a specific account:
   account ID, customer name, account status, current balance in cents, and current overdraft limit in
   cents.
   *Scope note: account status and overdraft limit extend the field list given in the brief. This is a
   deliberate extension, retained because both are needed to interpret the other fields.*

4. **`REQ-004` (F):** The system shall allow an active account whose balance is exactly 0 cents to be
   closed, by marking it permanently as `CLOSED`. The account ID shall not be released.

5. **`REQ-027` (F):** The system shall reject an attempt to close an account whose balance is not
   exactly 0 cents, with `AccountNotEmptyException`, leaving the account status unchanged.

6. **`REQ-028` (F):** The system shall provide no means of reopening a closed account or returning it to
   status `ACTIVE`. **[TEAM DECISION]**

7. **`REQ-020` (F):** The system shall reject every operation on an account marked `CLOSED` - deposit,
   withdrawal, overdraft change and a repeated close - with `AccountClosedException`.

### 1.3.2 Account identity

8. **`REQ-010` (F / A-REQ):** An account ID shall be valid only if it consists of exactly 8 decimal
   digits, is not `00000000`, and is unique bank-wide across all accounts, both active and closed. The
   system shall reject any operation addressed to an ID that does not meet the format rules.

9. **`REQ-021` (F / A-REQ):** The system shall generate the account ID when an account is opened. The
   operator shall not supply it. **[TEAM DECISION]**

10. **`REQ-038` (F / A-REQ):** Every generated account ID shall satisfy `REQ-010` and shall not be in
    use by any existing account, active or closed. IDs shall be issued sequentially starting at
    `00000001`. **[TEAM DECISION]**

11. **`REQ-039` (F):** When no valid unused account ID remains, the system shall reject the opening of
    an account with a specific error and shall create no account.
    **[TEAM DECISION]**

12. **`REQ-015` (F / A-REQ):** The system shall reject every operation addressed to a non-existent
    account ID with `AccountNotFoundException`. This applies to all operations, not only to retrieving
    account details.

### 1.3.3 Customer assignment

13. **`REQ-013` (F / A-REQ):** The system shall assign every account to exactly one customer name that
    is not empty once trimmed, and shall reject the opening of an account otherwise.
    *Derived from `Q-10`: a customer is identified by the name on the account, so an empty name
    identifies no one and would aggregate every such account into a single customer in the reports of
    `REQ-008`. No maximum length or character restriction is specified; neither is required.*

14. **`REQ-024` (F):** The system shall permit multiple accounts to be assigned to the same customer
    name.

15. **`REQ-025` (C):** The system shall not maintain a separate customer entity and shall provide no
    means of deleting a customer.

16. **`REQ-026` (F):** The system shall compare customer names after trimming surrounding whitespace
    and shall ignore case when comparing them. This comparison rule shall be enforced in the domain
    layer, not in a persistence adapter. **[TEAM DECISION]**

### 1.3.4 Transactions

17. **`REQ-006` (F):** The system shall allow a strictly positive integer amount in cents to be
    deposited into an active account, increasing the balance by that amount.

18. **`REQ-005` (F):** The system shall allow a strictly positive integer amount in cents to be
    withdrawn from an active account, decreasing the balance by that amount, provided the resulting
    balance is not below the negative of that account's overdraft limit.

19. **`REQ-014` (F):** The system shall reject a deposit or withdrawal of exactly 0 cents, leaving the
    balance unchanged.

20. **`REQ-022` (F):** The system shall reject a deposit or withdrawal of a negative amount, leaving the
    balance unchanged.

21. **`REQ-017` (F):** The system shall reject a withdrawal whose amount exceeds the available funds
    including the account's overdraft limit, with a specific error, leaving the balance unchanged.

22. **`REQ-018` (F):** The system shall reject the opening of an account with a negative initial
    balance.
    *Derivation: the brief states "no negative balance allowed", and a newly opened account has an
    overdraft limit of 0 cents, so a negative initial balance would create a prohibited state. This
    requirement derives from the brief, not from the answer to `Q-01` - see `DEF-REQ-13` in the review
    log.*

23. **`REQ-032` (F):** The system shall cap both the account balance and the overdraft limit at
    1,000,000,000,000 cents. Any operation that would carry either beyond that cap shall be rejected
    with `InvalidAmountException`, leaving all state unchanged.
    **[TEAM DECISION]**

### 1.3.5 Overdraft

24. **`REQ-007` (F / A-REQ):** The system shall allow an individual overdraft limit, expressed in cents,
    to be set on a single active account.

25. **`REQ-016` (F):** The system shall allow an existing overdraft limit on an active account to be
    changed afterwards, upward or downward, provided the account's current balance is not below the
    negative of the new limit.

26. **`REQ-019` (F):** The system shall reject the granting or changing of an overdraft limit to a
    negative amount.

27. **`REQ-037` (F):** The system shall permit an overdraft limit to be granted on any active account,
    and shall not model customer eligibility for an overdraft.
    **[TEAM DECISION]**

### 1.3.6 Reporting

28. **`REQ-008` (F / A-REQ):** The system shall generate a report for a specific customer name, listing
    every account assigned to that name with its individual balance and the total balance across them.

29. **`REQ-009` (F / A-REQ):** The system shall generate a report across the whole bank, listing every
    existing account of every customer together with the bank's total balance.

30. **`REQ-029` (F):** Both reports shall include accounts with status `CLOSED`, and shall show the
    status of every account listed. **[TEAM DECISION]**

31. **`REQ-030` (F):** Both reports shall list accounts in ascending order of account ID.
    **[TEAM DECISION]**

32. **`REQ-031` (F):** A customer report requested for a name with no accounts shall return an empty
    report with a total balance of 0 cents, and shall not raise an error.
    **[TEAM DECISION]**

### 1.3.7 Interface and architecture

33. **`REQ-012` (NF / A-REQ):** The system shall provide a command-line interface through which the
    business logic can be executed interactively.

34. **`REQ-033` (F / A-REQ):** The command-line interface shall accept and display monetary amounts in
    euros and cents, with exactly two decimal digits (for example `25,00`).
    **[TEAM DECISION]**

35. **`REQ-035` (F / A-REQ):** The command-line interface shall accept both `,` and `.` as the decimal
    separator on input. **[TEAM DECISION]**

36. **`REQ-034` (NF / A-REQ):** Conversion between the interface representation and the internal
    representation shall use integer arithmetic exclusively. No floating-point or decimal type shall be
    used to hold a monetary value at any point. Input not matching the format of `REQ-033` shall be
    rejected without conversion.

37. **`REQ-011` (NF / A-REQ):** The system shall not use persistent database storage. All data shall be
    held in memory for the duration of a run.

38. **`REQ-023` (NF / A-REQ):** Data access shall be isolated behind an interface that can be replaced
    by a test double, so that business logic can be tested without a storage implementation.

---

## 1.4 Explicit Non-Requirements

| ID | Non-requirement | Source |
| :--- | :--- | :--- |
| `NR-01` | No transaction history and no audit trail. | `Q-19` |
| `NR-02` | No transfers between accounts. | `Q-20` |
| `NR-03` | No interest, fees or charges on balances or overdrafts. | `Q-22` |
| `NR-04` | No concurrent or multi-user access; single-threaded operation only. | `Q-23` |
| `NR-05` | No modelling of customer overdraft eligibility ("special customers"). | `Q-25` |
| `NR-06` | Currency is irrelevant; no multi-currency support. | Brief |
| `NR-07` | No graphical user interface. | Brief |
| `NR-08` | The wording and structure of command-line output are not specified. | `Q-24` |

## 1.5 Environment Assumptions

These were previously embedded as clauses inside `REQ-008` and `REQ-012`. Nothing in the software
enforces them, so they cannot be verified as requirements and are recorded as assumptions about the
operating environment instead. See `DEF-REQ-08` in the review log.

| ID | Assumption | Source |
| :--- | :--- | :--- |
| `ASM-01` | The system is operated exclusively by bank staff. Access control is organisational and physical, outside the software. | `Q-03` |
| `ASM-02` | A generated report may be shown to the customer by staff. The system provides no customer-facing access path. | `Q-04` |

## 1.6 Accepted Risks

| ID | Risk | Accepted because |
| :--- | :--- | :--- |
| `RISK-01` | Two distinct people with identical names are treated as one customer, and their balances are aggregated into a single report. | Follows necessarily from `Q-10`. Resolving it requires customer identifiers, which `Q-10` excludes. Decided in `Q-13`. |

---

## 1.7 Change Record

| Version | Date | Change |
| :--- | :--- | :--- |
| v1.0 | 11 Nov 2026 | Initial requirements specification derived from the brief. |
| v1.3 | 13 Nov 2026 | PO clarifications `Q-01`–`Q-10` incorporated; `REQ-017`–`REQ-020` added. |
| v2.0 | Dec 2026 | Migrated to English. Non-singular requirements split, unverifiable clauses reclassified as `ASM-01`/`ASM-02`, `Q-11`–`Q-26` decided, `REQ-021`–`REQ-039` added. Review record moved to `docs/01_requirements_review.md`. |
