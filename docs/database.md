# Baza de date

PostgreSQL, gestionată cu EF Core. Schema vine din `WebApp/Database/EntityConfigurations` și este creată de migrația `InitialCreate`, aplicată la pornirea aplicației.

```mermaid
erDiagram
    User {
        uuid Id PK
        varchar FirstName "character varying(255)"
        varchar LastName "character varying(255)"
        varchar Email UK "character varying(255)"
    }
    Trip {
        uuid Id PK
        varchar Name "character varying(255)"
        varchar Destination "character varying(255)"
        date StartDate
        date EndDate
        varchar Currency "character varying(3)"
    }
    TripMember {
        uuid TripId PK, FK
        uuid UserId PK, FK
    }
    Expense {
        uuid Id PK
        uuid TripId FK
        uuid PaidByUserId FK
        varchar Description "character varying(255)"
        numeric Amount "numeric(12,2)"
        date Date
        varchar SplitType "character varying(255)"
    }
    ExpenseShare {
        uuid ExpenseId PK, FK
        uuid UserId PK, FK
        numeric Amount "numeric(12,2)"
        numeric Percentage "numeric(5,2), optional"
    }
    TripEvent {
        uuid Id PK
        uuid TripId FK
        varchar Title "character varying(255)"
        varchar Location "character varying(255)"
        timestamp StartsAt "timestamp without time zone"
        numeric EstimatedCost "numeric(12,2), optional"
    }
    Settlement {
        uuid Id PK
        uuid TripId FK
        uuid FromUserId FK
        uuid ToUserId FK
        numeric Amount "numeric(12,2)"
        timestamptz CreatedAt "timestamp with time zone"
    }

    Trip ||--o{ TripMember : "are"
    User ||--o{ TripMember : "participa"
    Trip ||--o{ Expense : "are"
    User ||--o{ Expense : "PaidByUserId"
    Expense ||--o{ ExpenseShare : "se imparte in"
    User ||--o{ ExpenseShare : "datoreaza"
    Trip ||--o{ TripEvent : "are"
    Trip ||--o{ Settlement : "are"
    User ||--o{ Settlement : "FromUserId"
    User ||--o{ Settlement : "ToUserId"
```

## Chei și indexuri

- `TripMember` are cheia compusă `TripId` + `UserId`.
- `ExpenseShare` are cheia compusă `ExpenseId` + `UserId`.
- `User.Email` are index unic. Aplicația salvează emailul fără spații la capete și cu litere mici.
- `SplitType` se salvează ca text: `Equal`, `Exact` sau `Percentage`.

Soldurile nu se salvează. Se calculează din `Expense`, `ExpenseShare` și `Settlement`.

## Reguli de ștergere

| Relație | La ștergerea părintelui |
|---|---|
| `Trip` → `TripMember`, `Expense`, `TripEvent`, `Settlement` | Cascade: se șterg |
| `Expense` → `ExpenseShare` | Cascade: se șterg |
| `User` → `TripMember.UserId` | Restrict: ștergerea este blocată |
| `User` → `Expense.PaidByUserId` | Restrict: ștergerea este blocată |
| `User` → `ExpenseShare.UserId` | Restrict: ștergerea este blocată |
| `User` → `Settlement.FromUserId`, `Settlement.ToUserId` | Restrict: ștergerea este blocată |
