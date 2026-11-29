# 2. Domain Modeling, User Stories & Architecture

## 2.1 Domain Model (Mermaid Class Diagram)

```mermaid
classDiagram
    class BankingService {
      -AccountRepository accountRepository
      +openAccount(accountId: AccountId, customerName: String, initialDepositInCents: long) Account
      +getAccountDetails(accountId: AccountId) Account
      +closeAccount(accountId: AccountId) void
      +deposit(accountId: AccountId, amountInCents: long) void
      +withdraw(accountId: AccountId, amountInCents: long) void
      +setOverdraftLimit(accountId: AccountId, newLimitInCents: long) void
      +generateCustomerReport(customerName: String) CustomerReport
      +generateBankReport() BankReport
    }

    class Account {
      -AccountId accountId
      -String customerName
      -AccountStatus status
      -long balanceInCents
      -long overdraftLimitInCents
      +deposit(amountInCents: long) void
      +withdraw(amountInCents: long) void
      +setOverdraftLimit(newLimitInCents: long) void
      +close() void
      +getAccountId() AccountId
      +getCustomerName() String
      +getStatus() AccountStatus
      +getBalanceInCents() long
      +getOverdraftLimitInCents() long
    }

    class AccountId {
      <<Value Object>>
      -String value
      +AccountId(value: String)
      +getValue() String
    }

    class AccountStatus {
      <<enumeration>>
      ACTIVE
      CLOSED
    }

    class AccountRepository {
      <<interface>>
      +save(account: Account) void
      +findById(accountId: AccountId) Optional~Account~
      +existsById(accountId: AccountId) boolean
      +findByCustomerName(customerName: String) List~Account~
      +findAll() List~Account~
    }

    class InMemoryAccountRepository {
      -Map~AccountId, Account~ storage
      +save(account: Account) void
      +findById(accountId: AccountId) Optional~Account~
      +existsById(accountId: AccountId) boolean
      +findByCustomerName(customerName: String) List~Account~
      +findAll() List~Account~
    }

    class CustomerReport {
      <<Value Object>>
      -String customerName
      -List~Account~ accounts
      -long totalBalanceInCents
    }

    class BankReport {
      <<Value Object>>
      -List~Account~ accounts
      -long totalBankBalanceInCents
    }

    BankingService --> AccountRepository : uses
    InMemoryAccountRepository ..|> AccountRepository : implements
    AccountRepository "1" o-- "0..*" Account : manages
    Account *-- AccountId : has
    Account --> AccountStatus : status
    BankingService ..> CustomerReport : creates
    BankingService ..> BankReport : creates
```

---

## 2.2 System Architecture

Das System folgt einer **4-stufigen Schichtenarchitektur (Layered Architecture)** mit konsequenter **Dependency Inversion (Ports & Adapters)**, um eine strikte Trennung der Verantwortlichkeiten (*Separation of Concerns*) sowie eine hohe Testbarkeit für Unit-, Integrations- und End-to-End-Tests sicherzustellen.

### 2.2.1 Architekturschichten

1. **Presentation Layer (`CLI Frontend` – `REQ-012`)**
   * **Verantwortung:** Stellt das interaktive Konsolenmenü für das Bankpersonal bereit. Nimmt Eingaben entgegen, wandelt Geldbeträge in Ganzzahl-Cents (`long`) um, ruft die entsprechenden Use Cases im `BankingService` auf und gibt Ergebnisse oder gefangene Exceptions als verständliche Meldungen aus.
   * **Architektur-Regel:** Enthält keinerlei Geschäftslogik oder direkte Datenzugriffe.

2. **Application Layer (`BankingService`)**
   * **Verantwortung:** Orchestriert die fachlichen Anwendungsfälle (`openAccount`, `getAccountDetails`, `closeAccount`, `deposit`, `withdraw`, `setOverdraftLimit`, `generateCustomerReport`, `generateBankReport`). Prüft vor der Kontoerstellung die bankweite Eindeutigkeit der `AccountId` (`REQ-010`) und aggregiert Kontodaten für Kunden- und Bankberichte (`REQ-008`, `REQ-009`).
   * **Architektur-Regel:** Ist vollständig unabhängig von der Konsolendarstellung und der konkreten Speichertechnologie.

3. **Domain Layer (`Account`, `AccountId`, `AccountStatus`, Domain Exceptions)**
   * **Verantwortung:** Bildet den fachlichen Kern ohne externe Abhängigkeiten (*Zero Dependencies*). Erzwingt alle fachlichen Invarianten direkt in den Entitäten und Value Objects (z. B. 8-stelliges ID-Format $\neq$ `00000000`, Sperre aller Operationen im Zustand `CLOSED`, Schließen nur bei Saldo $= 0\text{ Cents}$, Prüfung von Guthaben + Overdraft-Limit).
   * **SQE-Vorteil:** Kann isoliert und ohne Mocks durch schnelle Unit-Tests gegen alle fachlichen Grenzfälle getestet werden.

4. **Persistence Layer (`AccountRepository` Interface & `InMemoryAccountRepository` – `REQ-011`)**
   * **Port (`AccountRepository` Interface):** Definiert den Datenzugriffsvertrag (`save`, `findById`, `existsById`, `findByCustomerName`, `findAll`). Eine `delete`-Methode existiert bewusst nicht, um die dauerhafte Speicherung geschlossener Konten (`REQ-004`, `REQ-010`) architektonisch durchzusetzen.
   * **Adapter (`InMemoryAccountRepository`):** Hält alle Konten in einer `Map<AccountId, Account>` im Arbeitsspeicher ohne dauerhafte Datenbank-Persistenz. Für isolierte Service-Tests kann das Interface jederzeit durch Test-Doubles/Mocks ersetzt werden.

### 2.2.2 Architektur-Entscheidungen (ADRs)

| Entscheidung | Gewählte Lösung | Begründung (Traceability zu A-REQs) |
| :--- | :--- | :--- |
| **Geld- & ID-Datentypen** | `long` (Cents) & Value Object `AccountId` (`String`) | Verhindert Rundungsfehler (`Q-01`), Integer-Overflows bei unbegrenzten Einzahlungen (`REQ-006`) sowie den Verlust führender Nullen bei Konto-IDs wie `01234567` (`REQ-010`). |
| **Kundenmodell** | `String customerName` direkt am `Account` | Vermeidet unnötige Entitäten und Löschlogik, da Kunden laut PO ausschließlich über ihren Namen identifiziert werden (`Q-10`, `REQ-013`). |
| **Löschstrategie** | Soft-Delete über `AccountStatus.CLOSED` | Garantiert, dass vergebene Konto-IDs nie wiederverwendet werden (`REQ-010`) und geschlossene Konten für spätere Zugriffe blockiert sind (`REQ-004`, `REQ-020`). |
| **Datenhaltung** | Repository-Pattern mit In-Memory-Mock | Erfüllt die Vorgabe nach fehlender Persistenz und isolierter Testbarkeit über ein gemocktes Datenbank-Interface (`REQ-011`). |

---

## 2.3 User Stories & Acceptance Criteria

Die folgenden atomaren User Stories decken sämtliche Anforderungen ab und dienen als direkte Grundlage für die späteren **End-to-End-Tests (E2E)** über das CLI-Frontend (`REQ-012`).

---

### `US-01`: Konto ohne Startguthaben eröffnen (`REQ-001`, `REQ-010`, `REQ-013`)
**Als** Bankmitarbeiter **möchte ich** ein neues Konto mit einer 8-stelligen Konto-ID und $0\text{ Cents}$ Startguthaben für einen Kunden eröffnen, **um** diesem ein leeres Konto bereitzustellen.

**Akzeptanzkriterien:**
* **Given** die Konto-ID `12345678` ist noch nicht vergeben
* **When** ich ein Konto mit ID `12345678`, Kundenname `"Max Mustermann"` und `0` Cents Startguthaben erstelle
* **Then** wird das Konto im Status `ACTIVE` mit einem Saldo von `0` Cents und einem Overdraft-Limit von `0` Cents gespeichert.

---

### `US-02`: Konto mit Startguthaben eröffnen (`REQ-002`, `REQ-010`, `REQ-013`, `REQ-018`)
**Als** Bankmitarbeiter **möchte ich** ein neues Konto mit einem positiven Startguthaben eröffnen, **um** die Ersteinzahlung des Kunden direkt bei der Kontoerstellung zu verbuchen.

**Akzeptanzkriterien:**
* **Given** die Konto-ID `87654321` ist noch nicht vergeben
* **When** ich ein Konto mit ID `87654321`, Kundenname `"Max Mustermann"` und `15000` Cents Startguthaben erstelle
* **Then** wird das Konto im Status `ACTIVE` mit einem Saldo von `15000` Cents gespeichert.
* **And** eine Erstellung mit negativem Startguthaben (z. B. `-100` Cents) wird mit einer Fehlermeldung abgelehnt.

---

### `US-03`: Ungültige oder doppelte Konto-ID ablehnen (`REQ-010`)
**Als** Bankmitarbeiter **möchte ich**, dass ungültige oder bereits existierende Konto-IDs bei der Kontoeröffnung blockiert werden, **um** Eindeutigkeit und Formatkonformität im System sicherzustellen.

**Akzeptanzkriterien:**
* **Given** das Konto `12345678` existiert bereits (aktiv oder geschlossen) im System
* **When** ich versuche ein Konto mit `00000000`, `1234` (nicht 8 Ziffern), `1234abcd` (keine reinen Ziffern) oder `12345678` (Duplikat) zu eröffnen
* **Then** schlägt die Kontoeröffnung mit einer Fehlermeldung fehl und es wird kein neues Konto angelegt.

---

### `US-04`: Kontodetails abrufen (`REQ-003`, `REQ-015`)
**Als** Bankmitarbeiter **möchte ich** die Details eines bestehenden Kontos abfragen, **um** Konto-ID, Kundenname, Status, Overdraft-Limit und aktuellen Kontostand einzusehen.

**Akzeptanzkriterien:**
* **Given** das Konto `12345678` gehört `"Max Mustermann"` und hat `25000` Cents Saldo
* **When** ich die Kontodetails für `12345678` abfrage
* **Then** erhalte ich Konto-ID `12345678`, Name `"Max Mustermann"`, Status `ACTIVE` und Saldo `25000` Cents.
* **And** die Abfrage einer nicht existierenden Konto-ID (`99999999`) liefert eine `AccountNotFoundException`.

---

### `US-05`: Konto schließen (`REQ-004`, `REQ-020`)
**Als** Bankmitarbeiter **möchte ich** ein Konto mit einem Kontostand von exakt $0\text{ Cents}$ schließen, **um** nicht mehr benötigte Konten dauerhaft für weitere Buchungen zu sperren.

**Akzeptanzkriterien:**
* **Given** das aktive Konto `12345678` hat einen Saldo von `0` Cents
* **When** ich das Konto `12345678` schließe
* **Then** wechselt der Kontostatus auf `CLOSED` und weitere Ein-/Auszahlungen, Overdraft-Änderungen oder erneutes Schließen werden mit einer `AccountClosedException` abgelehnt.
* **And** ein Schließversuch bei einem Saldo ungleich `0` Cents (z. B. `500` Cents oder `-500` Cents) wird abgelehnt.

---

### `US-06`: Geld auf ein Konto einzahlen (`REQ-006`, `REQ-014`, `REQ-020`)
**Als** Bankmitarbeiter **möchte ich** einen positiven Betrag in Cents auf ein aktives Konto einzahlen, **um** das Guthaben des Kunden zu erhöhen.

**Akzeptanzkriterien:**
* **Given** das aktive Konto `12345678` hat einen Saldo von `10000` Cents
* **When** ich `5025` Cents auf das Konto einzahle
* **Then** beträgt der neue Kontostand `15025` Cents.
* **And** Einzahlungen von `0` Cents oder negativen Beträgen (`-500` Cents) werden abgelehnt, ohne den Saldo zu verändern.

---

### `US-07`: Geld von einem Konto abheben (`REQ-005`, `REQ-014`, `REQ-017`, `REQ-020`)
**Als** Bankmitarbeiter **möchte ich** einen positiven Betrag in Cents von einem aktives Konto abheben, **um** dem Kunden Bargeld innerhalb seines Guthabens (inkl. Overdraft) auszuzahlen.

**Akzeptanzkriterien:**
* **Given** das aktive Konto `12345678` hat `10000` Cents Saldo und `0` Cents Overdraft-Limit
* **When** ich `4000` Cents abhebe
* **Then** beträgt der neue Kontostand `6000` Cents.
* **And** eine Abhebung von `10001` Cents (über dem verfügbaren Rahmen), `0` Cents oder `-200` Cents wird abgelehnt und der Saldo bleibt unverändert.

---

### `US-08`: Overdraft-Limit gewähren und anpassen (`REQ-007`, `REQ-016`, `REQ-019`)
**Als** Bankmitarbeiter **möchte ich** für ein einzelnes Konto ein Overdraft-Limit festlegen oder nachträglich ändern, **um** ausgewählten Kunden eine vereinbarte Kontoüberziehung zu ermöglichen.

**Akzeptanzkriterien:**
* **Given** das aktive Konto `12345678` hat `0` Cents Saldo
* **When** ich ein Overdraft-Limit von `50000` Cents setze und anschließend `30000` Cents abhebe
* **Then** ist die Abhebung erfolgreich und der Kontostand beträgt `-30000` Cents.
* **And** eine Reduzierung des Limits unter den aktuellen negativen Saldo (z. B. auf `20000` Cents bei `-30000` Cents Saldo) oder ein negatives Limit (`-100` Cents) wird abgelehnt.

---

### `US-09`: Kunden-Gesamtbericht erstellen (`REQ-008`, `REQ-013`)
**Als** Bankmitarbeiter **möchte ich** einen Gesamtbericht für einen bestimmten Kundennamen generieren, **um** dem Kunden eine Übersicht aller seiner Konten samt Gesamtsaldo zur Einsicht bereitzustellen.

**Akzeptanzkriterien:**
* **Given** `"Max Mustermann"` besitzt Konto `11111111` (`10000` Cents) und Konto `22222222` (`-2500` Cents)
* **When** ich den Kundenbericht für `"Max Mustermann"` generiere
* **Then** listet der Bericht beide Konten mit ihren Einzelsalden auf und weist einen Gesamtsaldo von `7500` Cents aus.

---

### `US-10`: Bank-Gesamtbericht erstellen (`REQ-009`)
**Als** Bankmitarbeiter **möchte ich** einen Gesamtbericht über alle Konten der Bank generieren, **um** den aktuellen Gesamtsaldo aller Kundeneinlagen und -überziehungen zu prüfen.

**Akzeptanzkriterien:**
* **Given** in der Bank existieren Konten mit den Salden `10000` Cents, `20000` Cents und `-5000` Cents
* **When** ich den Bank-Gesamtbericht generiere
* **Then** enthält der Bericht alle Konten und weist einen Bank-Gesamtsaldo von `25000` Cents aus.

---

### `US-11`: Interaktive Steuerung über das CLI-Frontend (`REQ-012`)
**Als** Bankmitarbeiter **möchte ich** alle Bankfunktionen über ein interaktives Konsolenmenü (CLI) auswählen und ausführen, **um** das System ohne direkte Code-Aufrufe bedienen zu können.

**Akzeptanzkriterien:**
* **Given** die CLI-Anwendung wurde gestartet
* **When** ich im Hauptmenü eine Aktion auswähle, die abgefragten Parameter eingebe und anschließend das Programm beende
* **Then** führt das System die gewünschte Aktion aus, zeigt das Ergebnis bzw. eine verständliche Fehlermeldung auf der Konsole an und beendet sich sauber beim Beenden-Befehl.

---

## 2.4 Requirements Traceability Matrix (RTM)

| Requirement | User Story / Architektur-Komponente | Nachweis / Verifikation |
| :--- | :--- | :--- |
| `REQ-001` | `US-01` (`BankingService.openAccount`) | Unit- & E2E-Test: Kontoeröffnung mit `0` Cents |
| `REQ-002` | `US-02` (`BankingService.openAccount`) | Unit- & E2E-Test: Kontoeröffnung mit positivem Startguthaben |
| `REQ-003` | `US-04` (`BankingService.getAccountDetails`) | Unit- & E2E-Test: Abfrage aller Kontodaten |
| `REQ-004` | `US-05` (`Account.close`, `AccountStatus.CLOSED`) | Unit- & E2E-Test: Schließen bei Saldo `0`, ID bleibt belegt |
| `REQ-005` | `US-07` (`Account.withdraw`) | Unit- & E2E-Test: Abhebung innerhalb des Guthabens |
| `REQ-006` | `US-06` (`Account.deposit`) | Unit- & E2E-Test: Einzahlung positiver `long`-Beträge |
| `REQ-007` | `US-08` (`Account.setOverdraftLimit`) | Unit- & E2E-Test: Überziehung bis zum gewährten Limit |
| `REQ-008` | `US-09` (`BankingService.generateCustomerReport`) | Unit- & E2E-Test: Aggregation aller Konten eines Kundennamens |
| `REQ-009` | `US-10` (`BankingService.generateBankReport`) | Unit- & E2E-Test: Aggregation aller Bankkonten |
| `REQ-010` | `US-01`, `US-02`, `US-03` (`AccountId`, `existsById`) | Unit- & E2E-Test: Format (8 Ziffern $\neq$ `00000000`) & Eindeutigkeit |
| `REQ-011` | Architektur 2.2.1 (`AccountRepository` / Mock) | Service-Tests mit Mock / `InMemoryAccountRepository` |
| `REQ-012` | `US-11`, Architektur 2.2.1 (`CLI Frontend`) | E2E-Tests über die Konsolenschnittstelle |
| `REQ-013` | `US-01`, `US-02`, `US-09` (`Account.customerName`) | Mehrere Konten unter demselben Kundennamen |
| `REQ-014` | `US-06`, `US-07` (`Account.deposit`, `Account.withdraw`) | Unit-Test: Ablehnung von `0`-Cent-Transaktionen |
| `REQ-015` | `US-04` (`AccountNotFoundException`) | Unit- & E2E-Test: Operation auf unbekannte Konto-ID |
| `REQ-016` | `US-08` (`Account.setOverdraftLimit`) | Unit- & E2E-Test: Erhöhung und zulässige Reduzierung des Limits |
| `REQ-017` | `US-07` (`InsufficientFundsException`) | Unit- & E2E-Test: Ablehnung bei Überschreitung Guthaben + Overdraft |
| `REQ-018` | `US-02` (`InvalidAmountException`) | Unit- & E2E-Test: Ablehnung bei Startguthaben `< 0` |
| `REQ-019` | `US-08` (`InvalidAmountException`) | Unit- & E2E-Test: Ablehnung bei Overdraft-Limit `< 0` |
| `REQ-020` | `US-05` (`AccountClosedException`) | Unit- & E2E-Test: Ablehnung aller Operationen bei Status `CLOSED` |