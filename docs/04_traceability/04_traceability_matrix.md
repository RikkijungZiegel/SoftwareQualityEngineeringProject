# Traceability Matrix

Living document. Each commit fills the type, test method and commit cells for the requirements it
covers, in the same commit as the code - never as a catch-up pass. A requirement is ticked as done only
when every test case in its row has a test method; filled cells alone mean it is partly covered. The two
requirements verified by review are ticked once reviewed, and have no commit.

The commit column holds the test case id from the commit subject, not a hash: a commit cannot contain
its own hash. Resolve a row to its commit with `git log --grep "TC-05"`.

The reverse direction - every piece of code linked to at least one requirement - lives in the code:
each public type names its requirements in an XML doc `<remarks>` tag, so `grep -r "REQ-005" src/`
answers it.

| Requirement | User story | Test case | Type | Test method | Commit | Done |
| :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| `REQ-001` | US-01 | TC-02 | `Account` constructor | `Account_WithInitialBalanceInRange_IsCreatedWithThatBalance`, `Account_WhenCreated_KeepsTheGivenIdentity`, `Account_WhenCreated_IsActive`, `Account_WhenCreated_HasNoOverdraftLimit` | TC-02 | ✓ |
| `REQ-002` | US-02 | TC-02 | `Account` constructor | `Account_WithInitialBalanceInRange_IsCreatedWithThatBalance` | TC-02 | ✓ |
| `REQ-003` | US-04 | TC-20 | `BankingService.GetAccountDetails` | `GetAccountDetails_ReturnsAllFiveFields`, `GetAccountDetails_OfAClosedAccount_ShowsItClosed` | TC-20 | ✓ |
| `REQ-004` | US-05 | TC-08, TC-22 | `Account.Close`, `AccountStatus`, `BankingService` | `Close_AtZeroBalance_MarksTheAccountClosed`, `Close_AtZeroBalanceWithOverdraftLimit_MarksTheAccountClosed`, `AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay` | TC-08, TC-22 | ✓ |
| `REQ-005` | US-07 | TC-05, TC-22 | `Account.Withdraw`, `BankingService` | `Withdraw_WithinAvailableFunds_DecreasesBalance`, `Withdraw_AtExactlyAvailableFunds_Succeeds`, `AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay` | TC-05, TC-22 | ✓ |
| `REQ-006` | US-06 | TC-04 | `Account.Deposit` | `Deposit_OfPositiveAmountUpToMaximum_IncreasesBalance` | TC-04 | ✓ |
| `REQ-007` | US-08 | TC-07, TC-22 | `Account.SetOverdraftLimit`, `BankingService` | `SetOverdraftLimit_BetweenZeroAndMaximum_IsSet`, `AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay` | TC-07, TC-22 | ✓ |
| `REQ-008` | US-09, US-13 | TC-23, TC-31 | `ReportService.GenerateCustomerReport`, `CustomerReport` | `GenerateCustomerReport_ListsOnlyTheAccountsOfThatCustomer`, `GenerateCustomerReport_TotalsOnlyTheAccountsOfThatCustomer`, `GenerateCustomerReport_NamesTheRequestedCustomer`, `CustomerReport_ListsThatCustomersAccountsInOrderOfIdentity`, `CustomerReport_ShowsEachBalanceAndTheirTotal` | TC-31, TC-23 | ✓ |
| `REQ-009` | US-10 | TC-24, TC-31 | `ReportService.GenerateBankReport`, `BankReport` | `GenerateBankReport_ListsEveryAccountOfEveryCustomer`, `GenerateBankReport_TotalsEveryAccount`, `BankReport_ListsEveryAccountInOrderOfIdentity`, `BankReport_TotalsTheHoldingsOfTheBank` | TC-31, TC-24 | ✓ |
| `REQ-010` | US-03 | TC-01 | `AccountId` | `AccountId_WithEightDigitsNotAllZero_IsAccepted`, `AccountId_WithInvalidFormat_IsRejected`, `Account_WithUninitialisedAccountId_IsRejected` | TC-01 | ✓ |
| `REQ-011` | - | TC-18 | `InMemoryAccountRepository` | `FindById_ForASavedAccount_ReturnsIt`, `FindById_ForAnUnknownIdentity_ReturnsNull`, `Save_ForAnIdentityAlreadyStored_ReplacesTheStoredAccount`, `FindAll_OnANewRepository_HoldsNothingFromAnEarlierOne` | TC-18 | ✓ |
| `REQ-012` | US-11 | TC-25 – TC-30 | `BankingCli` | `Open_ReportsTheAssignedIdentity`, `Open_StoresTheAccountWithTheBalanceInCents`, `Details_ShowAllFiveFieldsWithAmountsInEuros`, `Details_ForAnUnknownOrMalformedIdentity_AreRefusedAndTheSessionGoesOn`, `UnknownChoice_IsIgnoredAndTheSessionGoesOn`, `Quit_EndsTheSession`, `EndOfInput_AtAnyPromptOfAnOpening_EndsTheSession`, `DepositAndWithdraw_ChangeTheStoredBalance`, `CustomerReport_AfterBookings_ShowsThatCustomersAccountsAndTotal`, `BankReport_AfterBookings_ShowsEveryAccountAndTheTotal`, `Close_MarksTheAccountClosedInItsDetails`, `AnyOperationOnAClosedAccount_IsRefusedReadablyAndTheSessionGoesOn`, `SetLimit_ThenWithdrawBeyondTheBalance_ShowsTheNegativeBalance`, `SetLimit_BelowTheCurrentOverdraftOrNegative_IsRefusedAndTheLimitKept`, `Amount_WithEitherSeparator_IsAcceptedAndShownWithAComma`, `MalformedAmount_IsAskedForAgainUntilItIsValid`, `MalformedAmount_InAnOperationOnAnAccount_IsAskedForAgain`, `WellFormedNegativeAmount_IsRefusedByTheDomainAndNotAskedForAgain`, `EndOfInput_WhileAnAmountIsAskedForAgain_EndsTheSession`, `CustomerReport_ForAnUnknownCustomer_IsEmptyWithATotalOfZero`, `Open_WithNoIdentityLeft_IsRefusedReadablyAndCreatesNoAccount`, `EndOfInput_InAnyOtherDialogue_EndsTheSessionWithoutAnAttempt` | TC-25, TC-26, TC-27, TC-28, TC-29, TC-30 | ✓ |
| `REQ-013` | US-01, US-02 | TC-03 | `Account` constructor | `Account_WithNonEmptyCustomerName_KeepsTheNameTrimmed`, `Account_WithCustomerNameEmptyAfterTrimming_IsRejected`, `Account_WithEmptyNameAndNegativeBalance_IsRejectedForTheName` | TC-03 | ✓ |
| `REQ-014` | US-06, US-07 | TC-04, TC-06 | `Account.Deposit`, `Account.Withdraw` | `Deposit_OfZero_IsRejectedAndBalanceUnchanged`, `Withdraw_OfZero_IsRejectedAndBalanceUnchanged` | TC-04, TC-06 | ✓ |
| `REQ-015` | US-04 | TC-20 | `BankingService` | `GetAccountDetails_ForAnUnknownIdentity_IsRejected`, `Deposit_ForAnUnknownIdentity_IsRejected`, `Withdraw_ForAnUnknownIdentity_IsRejected`, `SetOverdraftLimit_ForAnUnknownIdentity_IsRejected`, `CloseAccount_ForAnUnknownIdentity_IsRejected` | TC-20 | ✓ |
| `REQ-016` | US-08 | TC-07, TC-22 | `Account.SetOverdraftLimit`, `BankingService` | `SetOverdraftLimit_RaisedOrLoweredToTheCurrentOverdraft_IsChanged`, `SetOverdraftLimit_BelowTheCurrentOverdraft_IsRejectedAndLimitUnchanged`, `AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay` | TC-07, TC-22 | ✓ |
| `REQ-017` | US-07 | TC-05 | `Account.Withdraw` | `Withdraw_BeyondAvailableFunds_IsRejectedAndBalanceUnchanged` | TC-05 | ✓ |
| `REQ-018` | US-02 | TC-02 | `Account` constructor | `Account_WithNegativeInitialBalance_IsRejected` | TC-02 | ✓ |
| `REQ-019` | US-08 | TC-07 | `Account.SetOverdraftLimit` | `SetOverdraftLimit_ToNegativeAmount_IsRejectedAndLimitUnchanged` | TC-07 | ✓ |
| `REQ-020` | US-05, US-12 | TC-10, TC-22 | `Account`, `AccountStatus`, `BankingService` | `Deposit_OnClosedAccount_IsRejectedWhateverTheAmount`, `Withdraw_OnClosedAccount_IsRejectedWhateverTheAmount`, `SetOverdraftLimit_OnClosedAccount_IsRejectedWhateverTheLimit`, `Close_OnClosedAccount_IsRejected`, `AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay` | TC-10, TC-22 | ✓ |
| `REQ-021` | US-01, US-03 | TC-16, TC-21 | `IAccountIdGenerator`, `SequentialAccountIdGenerator`, `BankingService.OpenAccount` | `Next_OnANewGenerator_IssuesIdentitiesFromOne`, `OpenAccount_ForOneAccount_ConsultsTheGeneratorOnce`, `OpenAccount_ForThreeAccounts_ConsultsTheGeneratorThreeTimes`, `OpenAccount_ReturnsTheGeneratedIdentity`, `OperationsOnAnOpenedAccount_DoNotConsultTheGenerator` | TC-16, TC-21 | ✓ |
| `REQ-022` | US-06, US-07 | TC-04, TC-06 | `Account.Deposit`, `Account.Withdraw` | `Deposit_OfNegativeAmount_IsRejectedAndBalanceUnchanged`, `Withdraw_OfNegativeAmount_IsRejectedAndBalanceUnchanged` | TC-04, TC-06 | ✓ |
| `REQ-023` | - | TC-19 | `IAccountReader`, `IAccountWriter`, `BankingService` | `OpenAccount_SavesTheNewAccount`, `Deposit_SavesTheIncreasedBalance`, `Withdraw_SavesTheDecreasedBalance`, `SetOverdraftLimit_SavesTheNewLimit`, `CloseAccount_SavesTheClosedStatus`, `OpenAccount_WhenRejected_SavesNothing`, `Withdraw_WhenRejected_SavesNothing` | TC-19 | ✓ |
| `REQ-024` | US-09 | TC-03, TC-23 | `Account.IsHeldBy`, `ReportService.GenerateCustomerReport` | `IsHeldBy_SeveralAccountsUnderOneName_IsTrueForEach`, `CustomerReport_ListsThatCustomersAccountsInOrderOfIdentity` | TC-03, TC-23 | ✓ |
| `REQ-025` | - | review only | `Account` | review (design §3.3.3) | | ✓ |
| `REQ-026` | US-09 | TC-03 | `Account.IsHeldBy` | `IsHeldBy_SameNameIgnoringCaseAndSurroundingWhitespace_IsTrue`, `IsHeldBy_DifferentName_IsFalse` | TC-03 | ✓ |
| `REQ-027` | US-05 | TC-09, TC-22 | `Account.Close`, `BankingService` | `Close_AtPositiveBalance_IsRejectedAndStatusUnchanged`, `Close_AtNegativeBalance_IsRejectedAndStatusUnchanged`, `AccountLifecycle_FromOpeningThroughOverdraftToClosure_EnforcesEveryRuleOnTheWay` | TC-09, TC-22 | ✓ |
| `REQ-028` | US-12 | TC-10 | `Account`, `AccountStatus` | `ClosedAccount_AfterEveryOperation_RemainsClosed` | TC-10 | ✓ |
| `REQ-029` | US-09, US-10 | TC-18, TC-23, TC-24 | `IAccountReader`, `InMemoryAccountRepository`, `ReportService.GenerateCustomerReport`, `ReportService.GenerateBankReport` | `FindAll_WithActiveAndClosedAccounts_ReturnsBoth`, `FindById_ForAClosedAccount_ReturnsIt`, `CustomerReport_ShowsTheStatusOfEachAccount`, `BankReport_ShowsTheStatusOfEachAccount` | TC-18, TC-23, TC-24 | ✓ |
| `REQ-030` | US-09, US-10 | TC-11, TC-23, TC-24 | `BalanceSummary.Of`, `ReportService.GenerateCustomerReport`, `ReportService.GenerateBankReport` | `Of_AccountsInAnyOrder_ListsThemByAscendingIdentity`, `Of_OneOrMoreAccounts_TotalsTheirBalances`, `CustomerReport_ListsThatCustomersAccountsInOrderOfIdentity`, `BankReport_ListsEveryAccountInOrderOfIdentity` | TC-11, TC-23, TC-24 | ✓ |
| `REQ-031` | US-13 | TC-12, TC-31 | `BalanceSummary.Of`, `ReportService.GenerateCustomerReport` | `Of_NoAccounts_ListsNone`, `Of_NoAccounts_TotalsZero`, `GenerateCustomerReport_ForANameWithNoAccounts_IsEmptyWithATotalOfZero` | TC-12, TC-31 | ✓ |
| `REQ-032` | US-14 | TC-02, TC-04, TC-07 | `Account` constructor, `Account.Deposit`, `Account.SetOverdraftLimit` | `Account_WithInitialBalanceInRange_IsCreatedWithThatBalance`, `Account_WithInitialBalanceAboveMaximum_IsRejected`, `Deposit_OfPositiveAmountUpToMaximum_IncreasesBalance`, `Deposit_BeyondMaximumBalance_IsRejectedAndBalanceUnchanged`, `SetOverdraftLimit_BetweenZeroAndMaximum_IsSet`, `SetOverdraftLimit_AboveMaximum_IsRejectedAndLimitUnchanged` | TC-02, TC-04, TC-07 | ✓ |
| `REQ-033` | US-15 | TC-13, TC-14, TC-15 | `MoneyFormat.TryParseCents`, `MoneyFormat.Format` | `TryParseCents_WithEitherSeparator_YieldsTheCents`, `TryParseCents_OfANegativeAmount_YieldsNegativeCents`, `TryParseCents_OfMalformedInput_IsRejected`, `TryParseCents_AtTheEndOfTheRepresentableRange_YieldsTheCents`, `TryParseCents_BeyondTheRepresentableRange_IsRejected`, `Format_OfAnAmount_ShowsTwoDecimals`, `Format_OfANegativeAmount_ShowsOneLeadingSign` | TC-13, TC-14, TC-15 | ✓ |
| `REQ-034` | US-15 | review only | `MoneyFormat` | review (design §3.3.3) | | ✓ |
| `REQ-035` | US-15 | TC-13 | `MoneyFormat.TryParseCents` | `TryParseCents_WithEitherSeparator_YieldsTheCents` | TC-13 | ✓ |
| `REQ-037` | US-08 | TC-07 | `Account.SetOverdraftLimit` | `SetOverdraftLimit_OnAnyActiveAccount_IsGranted` | TC-07 | ✓ |
| `REQ-038` | US-03 | TC-16 | `SequentialAccountIdGenerator` | `Next_OnANewGenerator_IssuesIdentitiesFromOne`, `Next_CalledRepeatedly_IssuesStrictlyIncreasingIdentities`, `Next_PrimedWithAnIdentity_IssuesItAndThenItsSuccessor` | TC-16 | ✓ |
| `REQ-039` | US-16 | TC-17 | `SequentialAccountIdGenerator`, `AccountIdSpaceExhaustedException` | `Next_PrimedAtTheLastIdentity_IssuesIt`, `Next_AfterTheLastIdentity_IsRejected`, `Next_OnceExhausted_KeepsRejecting` | TC-17 | ✓ |

## Not verified by test

`REQ-025` and `REQ-034` have no test by design - the absence of a type cannot be asserted at runtime.
Both are verified by review, per `docs/03_design/03_design.md` §3.3.3. No test should be written for
them.

## Phase KPIs

The brief counts test *methods*, not parameterised cases, so every test figure here is a number of
methods. The 115 methods run as 254 cases.

| KPI | Value |
| :--- | :--- |
| Final requirements | 38 |
| User stories | 16 |
| Unit tests (test methods) | 86 |
| End-to-end tests (test methods) | 22 |
| Code coverage, all tests | 100% line, 100% branch |
| Integration tests (test methods) - *added, not a KPI of the brief* | 7 |

Integration tests have their own row so that they inflate neither figure the brief names. Coverage
excludes `Program.cs`, the composition root, as `docs/03_design/03_design.md` §3.1.3 specifies.
