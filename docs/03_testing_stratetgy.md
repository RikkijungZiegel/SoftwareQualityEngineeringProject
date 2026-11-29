# 3. Phase 3: Test Strategy, Test Design & Quality Assurance

## 3.1 Teststrategie & Testpyramide

Um die Qualität des Banking-Systems systematisch sicherzustellen und sämtliche in Phase 1 identifizierten Defekte (`DEF-REQ-01` bis `DEF-REQ-05`) sowie alle 20 Anforderungen (`REQ-001` bis `REQ-020`) abzusichern, folgt die Qualitätssicherung einer dreistufigen **Testpyramide**:

1. **Unit-Tests**
   * **Testobjekt:** Isolierte Klassen des Domain Layers (`Account`, `AccountId`) sowie des Application Layers (`BankingService`).
   * **Testmethodik:** White-Box-Tests (Zweigüberdeckung / Branch Coverage) und Black-Box-Tests (Äquivalenzklassenbildung & Grenzwertanalyse).
   * **Mocking-Strategie (`REQ-011`):** Beim Testen des `BankingService` wird das `AccountRepository`-Interface durch ein Test-Double / Mock ersetzt, um Geschäftslogik und Datenhaltung strikt isoliert zu prüfen.

2. **Integrations-Tests**
   * **Testobjekt:** Zusammenspiel zwischen `BankingService`, `Domain Layer` und der konkreten `InMemoryAccountRepository`-Implementierung.
   * **Fokus:** Überprüfung der zustandsbehafteten Abläufe über mehrere Operationen hinweg (z. B. Konto eröffnen $\rightarrow$ Overdraft setzen $\rightarrow$ abheben $\rightarrow$ Limit-Reduzierung blockieren $\rightarrow$ ausgleichen $\rightarrow$ schließen $\rightarrow$ Re-Opening/Buchung blockieren).

3. **End-to-End-Tests / Systemtests**
   * **Testobjekt:** Gesamtsystem inklusive `CLI Frontend` (`REQ-012`) über simulierte Standard-Ein- und Ausgabeströme (`stdin` / `stdout`).
   * **Fokus:** Vollständige Verifikation aller Akzeptanzkriterien der User Stories `US-01` bis `US-11` aus Sicht des Bankpersonals.

### Qualitätsziele (Definition of Done)
* **Requirement Coverage:** 100 % aller Anforderungen (`REQ-001` bis `REQ-020`) sind durch mindestens einen automatisierten Testfall abgedeckt.
* **Code Coverage:** Mindestens 90 % Line Coverage und 85 % Branch Coverage im Domain- und Application-Layer.
* **Regression:** Alle bestehenden Unit-, Integrations- und E2E-Tests laufen vor jedem Merge fehlerfrei durch (0 offene kritische Defects).

---

## 3.2 Testfallentwurf: Äquivalenzklassen & Grenzwertanalyse

Für die kritischsten Fachregeln wurden systematisch **Äquivalenzklassen (ÄK)** und **Grenzwerte (GW)** abgeleitet:

| Prüfgegenstand (REQs) | Gültige Äquivalenzklassen (Valid) | Ungültige Äquivalenzklassen (Invalid) | Abgeleitete Grenzwerte (Boundary Values) |
| :--- | :--- | :--- | :--- |
| **Account ID** (`REQ-010`) | `ÄK-ID-1`: Exakt 8 Ziffern (`0–9`), ungleich `00000000` und bankweit noch nicht vergeben (z. B. `01234567`, `99999999`) | `ÄK-ID-2`: Weniger als 8 Ziffern (`1234567`)<br>`ÄK-ID-3`: Mehr als 8 Ziffern (`123456789`)<br>`ÄK-ID-4`: Nicht-numerische Zeichen (`1234abcd`)<br>`ÄK-ID-5`: Reservierte Null-ID (`00000000`)<br>`ÄK-ID-6`: Bereits vergebene ID (aktiv oder `CLOSED`) | `00000000` (ungültig)<br>`00000001` (gültig)<br>7 Zeichen vs. 8 Zeichen vs. 9 Zeichen |
| **Startguthaben** (`REQ-001`, `REQ-002`, `REQ-018`) | `ÄK-INIT-1`: Ganzzahl in Cents $\ge 0$ (z. B. `0`, `15000`) | `ÄK-INIT-2`: Negative Ganzzahl $< 0$ (z. B. `-1`, `-500`) | `-1` Cent (ungültig)<br>`0` Cents (gültig)<br>`+1` Cent (gültig) |
| **Transaktionsbetrag** (`REQ-005`, `REQ-006`, `REQ-014`) | `ÄK-TX-1`: Strikt positive Ganzzahl in Cents $> 0$ (z. B. `1`, `5025`) | `ÄK-TX-2`: Betrag $= 0$ Cents<br>`ÄK-TX-3`: Negativer Betrag $< 0$ Cents (`-1`) | `-1` Cent (ungültig)<br>`0` Cents (ungültig)<br>`+1` Cent (gültig) |
| **Abhebungsrahmen** (`REQ-005`, `REQ-007`, `REQ-017`) | `ÄK-WD-1`: `balance - amount >= -overdraftLimit` | `ÄK-WD-2`: `balance - amount < -overdraftLimit` | Exakt verfügbares Limit (`balance + overdraft`) $\rightarrow$ gültig<br>Verfügbares Limit `+ 1 Cent` $\rightarrow$ ungültig (`InsufficientFundsException`) |
| **Overdraft-Limit Änderung** (`REQ-007`, `REQ-016`, `REQ-019`) | `ÄK-OD-1`: `newLimit >= 0` und `balance >= -newLimit` | `ÄK-OD-2`: `newLimit < 0` (`-1`)<br>`ÄK-OD-3`: `newLimit >= 0`, aber `balance < -newLimit` | `newLimit = -1` (ungültig)<br>`newLimit = 0` bei `balance = 0` (gültig)<br>`newLimit = abs(balance)` (gültig)<br>`newLimit = abs(balance) - 1` (ungültig) |
| **Kontoschließung** (`REQ-004`, `REQ-020`) | `ÄK-CL-1`: Konto ist `ACTIVE` und `balance == 0` | `ÄK-CL-2`: Konto ist `ACTIVE` und `balance > 0` (`+1`)<br>`ÄK-CL-3`: Konto ist `ACTIVE` und `balance < 0` (`-1`)<br>`ÄK-CL-4`: Konto ist bereits `CLOSED` | `balance = -1` Cent (ungültig)<br>`balance = 0` Cents (gültig)<br>`balance = +1` Cent (ungültig) |

---

## 3.3 Testspezifikation (Test Case Catalog)

| Test-ID | Teststufe | Abgedeckte REQs / US | Vorbedingung (Given) | Eingabe / Aktion (When) | Erwartetes Ergebnis (Then) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `TC-01` | Unit | `REQ-001`, `REQ-010`, `REQ-013` (`US-01`) | ID `01234567` existiert nicht | `openAccount("01234567", "Max Mustermann", 0L)` | Konto wird mit Status `ACTIVE`, `balance = 0`, `overdraft = 0` angelegt. |
| `TC-02` | Unit | `REQ-002`, `REQ-018` (`US-02`) | ID `87654321` existiert nicht | `openAccount("87654321", "Max Mustermann", 15000L)` und mit `-1L` | Bei `15000L`: Konto mit `15000` Cents erstellt; bei `-1L`: `InvalidAmountException`. |
| `TC-03` | Unit | `REQ-010` (`US-03`) | Konto `12345678` existiert (aktiv & geschlossen) | `openAccount` mit `"00000000"`, `"1234"`, `"1234abcd"`, `"12345678"` | Alle 4 Aufrufe werfen `InvalidAccountIdException` bzw. `DuplicateAccountIdException`. |
| `TC-04` | Unit | `REQ-003`, `REQ-015` (`US-04`) | Konto `12345678` existiert, `99999999` nicht | `getAccountDetails("12345678")` und `getAccountDetails("99999999")` | Liefert vollständige Daten für `12345678`; wirft `AccountNotFoundException` für `99999999`. |
| `TC-05` | Unit | `REQ-004`, `REQ-020` (`US-05`) | Konto `12345678` (`ACTIVE`, `balance = 0`) | `closeAccount("12345678")`, danach `deposit` / `withdraw` / `setOverdraftLimit` / `closeAccount` | Status wird `CLOSED`; alle Folgeoperationen werfen `AccountClosedException`. |
| `TC-06` | Unit | `REQ-004` (`US-05`) | Konto `12345678` hat `balance = 1` bzw. `-1` | `closeAccount("12345678")` | Schließen wird abgelehnt; Status bleibt `ACTIVE`. |
| `TC-07` | Unit | `REQ-006`, `REQ-014` (`US-06`) | Konto `12345678` hat `balance = 10000` | `deposit("12345678", 5025L)` sowie `0L` und `-500L` | Saldo wird `15025`; `0L` und `-500L` werfen `InvalidAmountException` (Saldo bleibt `15025`). |
| `TC-08` | Unit | `REQ-005`, `REQ-014`, `REQ-017` (`US-07`) | Konto `12345678` hat `balance = 10000`, `overdraft = 0` | `withdraw` mit `10000L`, danach auf frischem Konto `10001L` und `0L` | `10000L` ergibt Saldo `0`; `10001L` wirft `InsufficientFundsException`; `0L` wirft `InvalidAmountException`. |
| `TC-09` | Unit | `REQ-007`, `REQ-016`, `REQ-019` (`US-08`) | Konto `12345678` hat `balance = 0` | `setOverdraftLimit(50000L)` $\rightarrow$ `withdraw(30000L)` $\rightarrow$ `setOverdraftLimit(29999L)` und `-1L` | Saldo wird `-30000`; Reduzierung auf `29999L` sowie `-1L` werden abgelehnt. |
| `TC-10` | Integration | `REQ-008`, `REQ-013` (`US-09`) | `"Max Mustermann"` hat Konten `11111111` (`10000`) & `22222222` (`-2500`) | `generateCustomerReport("Max Mustermann")` | Report enthält beide Konten und berechnet `totalBalanceInCents = 7500`. |
| `TC-11` | Integration | `REQ-009` (`US-10`) | Bank hat Konten mit `10000`, `20000` und `-5000` Cents | `generateBankReport()` | Report listet alle 3 Konten und berechnet `totalBankBalanceInCents = 25000`. |
| `TC-12` | E2E (CLI) | `REQ-012` (`US-11`) | CLI-Anwendung gestartet | Menüauswahl: Konto anlegen $\rightarrow$ einzahlen $\rightarrow$ Details anzeigen $\rightarrow$ Beenden | Alle Ausgaben erscheinen korrekt formatiert auf `stdout`; Programm beendet sich mit Exit-Code `0`. |

---

## 3.4 SQE-Maßnahmen & Testprotokollierung in Phase 3

1. **Test-Driven Verification & Isolation (`REQ-011`):**
   * Alle Domänenklassen (`Account`, `AccountId`) wurden zuerst ohne externe Abhängigkeiten gegen die Grenzwert-Testfälle (`TC-01` bis `TC-09`) geprüft.
   * Der `BankingService` wurde sowohl mit einem gemockten `AccountRepository` (Verifikation der Aufrufinteraktionen und Exception-Weiterleitung) als auch integriert mit dem `InMemoryAccountRepository` (`TC-10`, `TC-11`) getestet.
2. **Code Review & Statische Codeanalyse:**
   * Vor Abschluss der Implementierung wurde ein Peer-Review anhand einer Checkliste durchgeführt: Keine `float`/`double`-Typen für Geldbeträge (`Q-01`), vollständige Kapselung der Domäneninvarianten in `Account` (kein Umgehen über Setter), sowie saubere Exception-Behandlung im CLI-Layer ohne Stacktrace-Abbrüche (`US-11`).
3. **Traceability-Nachweis:**
   * Über die Test-IDs `TC-01` bis `TC-12` sind sämtliche 20 Anforderungen (`REQ-001` bis `REQ-020`) sowie alle 11 User Stories (`US-01` bis `US-11`) vollständig verifiziert.