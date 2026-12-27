# Arhitectura

Roundtrip este un singur proiect ASP.NET Core MVC (.NET 10), organizat pe straturi.

```mermaid
flowchart TD
    B["Browser"] --> C["Controllers"]
    C --> V["Views (Razor)"]
    V -->|HTML| B
    C --> I["Interfețe de servicii"]
    I --> S["Servicii"]
    S --> P["Împărțire și simplificarea datoriilor"]
    S --> D["WebAppDatabaseContext (EF Core)"]
    D --> DB[("PostgreSQL")]
```

## Straturile

| Strat | Folder | Ce face |
|---|---|---|
| Views | `WebApp/Views` | Afișează paginile și formularele. Primesc modele din `WebApp/Models`, nu entități. |
| Controllers | `WebApp/Controllers` | Primesc cererea, apelează serviciul și întorc o pagină sau un redirect. Nu folosesc contextul bazei de date. |
| Modele | `WebApp/Models` | Datele formularelor și paginilor, regulile de validare și `OperationResult`. |
| Interfețe | `WebApp/Services/Abstractions` | Contractele serviciilor. |
| Servicii | `WebApp/Services/Implementations` | Regulile aplicației și lucrul cu baza de date. |
| Împărțire | `WebApp/Services/Splitting` | Calculul părților unei cheltuieli, fără bază de date. |
| Date | `WebApp/Database` | `WebAppDatabaseContext`, entitățile, configurările și migrațiile. |

`DebtSimplifier` și strategiile de împărțire sunt clase fără bază de date, deci se testează direct.

## SOLID

| Principiu | Clase concrete | Fișiere |
|---|---|---|
| **S** – Single Responsibility | `TripService` ține regulile excursiilor. `DebtSimplifier` doar calculează plățile. `FormController` doar transformă un `OperationResult` în răspuns. | `WebApp/Services/Implementations/TripService.cs`, `WebApp/Services/Implementations/DebtSimplifier.cs`, `WebApp/Controllers/FormController.cs` |
| **O** – Open/Closed | `SplitStrategyResolver` primește toate implementările `ISplitStrategy`. Un mod nou de calcul este o clasă nouă, iar strategiile existente și resolverul nu se schimbă. | `WebApp/Services/Splitting/SplitStrategyResolver.cs` |
| **L** – Liskov Substitution | `EqualSplitStrategy`, `ExactSplitStrategy` și `PercentageSplitStrategy` se folosesc la fel prin `ISplitStrategy`: date greșite dau un rezultat eșuat, iar părțile dau exact totalul. | `WebApp/Services/Abstractions/ISplitStrategy.cs`, `WebApp/Services/Splitting/` |
| **I** – Interface Segregation | `ITripService` (excursii) este separat de `ITripMemberService` (participanți). `ExpenseService` și `BalanceService` folosesc `ITripMemberService` și nu au nevoie de `ITripService`. | `WebApp/Services/Abstractions/ITripService.cs`, `WebApp/Services/Abstractions/ITripMemberService.cs` |
| **D** – Dependency Inversion | Controllerele depind de interfețe. Legătura cu clasele concrete se face într-un singur loc, de exemplu `AddScoped<IExpenseService, ExpenseService>()`. | `WebApp/Program.cs` |

Pentru un mod nou de împărțire mai trebuie: o valoare în enumul `SplitType`, o înregistrare în `Program.cs` și un nume în `SplitTypeNames`. Se verifică și `wwwroot/js/expense-form.js` (afișarea coloanei de valori și eticheta ei). Strategia spune și ce valoare a introdus fiecare participant (`GetEnteredValue`), așa că `ExpenseService` nu se schimbă.

## Drumul unei cereri: adăugarea unei cheltuieli

1. Formularul din `Views/Expense/Create.cshtml` trimite un POST la `ExpenseController.Create`.
2. ASP.NET Core verifică tokenul antiforgery și completează `ExpenseFormModel`. Numerele se citesc cu punct zecimal (cultura invariantă).
3. Dacă `ModelState` nu este valid, formularul se afișează din nou cu erorile.
4. Controllerul apelează `IExpenseService.AddExpense`.
5. `ExpenseService` verifică excursia direct în `WebAppDatabaseContext`, apoi plătitorul și participanții prin `ITripMemberService`.
6. `ISplitStrategyResolver` alege strategia, iar `Split` calculează părțile.
7. Serviciul creează un `Expense` cu rândurile `ExpenseShare` și apelează `SaveChangesAsync` pe `WebAppDatabaseContext`, care le scrie în PostgreSQL.
8. La succes, utilizatorul este redirecționat la lista de cheltuieli. La eșec, mesajul din `OperationResult` apare în formular.
