# P1 - Book Lending API

A book lending REST API built with ASP.NET Core and EF Core. Members borrow books, books come
back, and the interesting part is the rules in between: a book that is already on loan cannot be
borrowed again, members are capped at a fixed number of open loans, and every loan carries a due
date that turns into an overdue calculation.

The point of the project is the middle layer. Anything can expose a table over HTTP; this one has
to answer questions like "may this member take this book today" that no single record can answer
on its own.

## Stack

- C# / ASP.NET Core Web API (.NET 10)
- EF Core 10, code-first with migrations, against SQL Server LocalDB
- FluentValidation for request validation
- Swagger / OpenAPI for the interactive docs
- xUnit v3, NSubstitute and `WebApplicationFactory` for the tests

## Layout

```
P1.slnx
├─ src/P1.Domain           entities, lending policy, domain exceptions - no dependencies at all
├─ src/P1.Application      DTOs, services holding the rules, persistence abstractions, validators
├─ src/P1.Infrastructure   EF Core DbContext, entity configurations, migrations, repositories
├─ src/P1.Api              controllers, DI composition root, middleware, OpenAPI
└─ tests/P1.Tests          unit tests over the services, integration tests over the HTTP surface
```

Dependencies point inwards:

```
  Api ─────────────► Application ─────────────► Domain
   │                      ▲
   └──► Infrastructure ───┘
```

The API references Infrastructure only as the composition root, which is what keeps the
application layer free of EF Core. `P1.Domain` has no package references whatsoever, so the rules
of the domain cannot quietly acquire a dependency on a database or a web framework.

## The domain

Three entities. `Book` and `Member` are records of fact; `Loan` is the one with behaviour, because
it is the one that can be late.

| Rule | Where it lives | Refusal code |
| --- | --- | --- |
| A book on loan cannot be borrowed again | `LoanService`, plus a filtered unique index | `book_already_on_loan` |
| A member may hold at most `MaxActiveLoansPerMember` books | `LoanService` | `loan_limit_reached` |
| A member holding something overdue cannot borrow | `LoanService` | `member_has_overdue_loan` |
| A deactivated member cannot borrow | `LoanService` | `member_inactive` |
| A loan cannot be returned twice | `Loan.Return` | `loan_already_returned` |
| An overdue loan cannot be renewed | `Loan.Renew` | `overdue_loan_cannot_be_renewed` |
| A loan may be renewed at most `MaxRenewals` times | `Loan.Renew` | `renewal_limit_reached` |
| ISBNs are unique across the catalogue | `BookService`, plus a unique index | `duplicate_isbn` |
| Email addresses are unique across members | `MemberService`, plus a unique index | `duplicate_email` |
| A book on loan, or with loan history, cannot be deleted | `BookService` | `book_on_loan_cannot_be_deleted`, `book_has_loan_history` |
| A member holding books cannot be deactivated | `MemberService` | `member_has_active_loans` |

Rules that are questions about several records at once live in the service layer. Rules that a
single loan can answer about itself live on the entity. Both kinds surface as
`BusinessRuleViolationException`, which the API turns into a 409 carrying the code above -
clients branch on the code, not on the message.

Two things are worth calling out:

- **Overdue counts part days as whole days.** An hour late is a day late, which is how a library
  charges for it. A returned loan keeps reporting how late it *was*, rather than forgetting once
  the book is back.
- **The database enforces the central rule too.** `UX_Loans_ActiveBook` is a unique index on
  `Loans(BookId)` filtered to `WHERE ReturnedAtUtc IS NULL`, so a book may have any number of past
  loans but only one open one. The service check produces the good error message; the index is
  what holds when two requests arrive at the same instant. A violation is translated back into
  the same `book_already_on_loan` answer, so both paths look identical from outside.

Lending policy is configuration, not constants:

```json
"Lending": {
  "MaxActiveLoansPerMember": 5,
  "LoanPeriodDays": 14,
  "MaxRenewals": 2
}
```

It is validated at startup, so a nonsensical policy stops the application rather than producing
strange loans hours later.

## Endpoints

| Method | Route | What it does |
| --- | --- | --- |
| `GET` | `/api/books` | Search the catalogue: `search`, `author`, `availableOnly`, `page`, `pageSize` |
| `GET` | `/api/books/{id}` | One book, with the loan holding it if there is one |
| `POST` | `/api/books` | Add a book |
| `PUT` | `/api/books/{id}` | Update a book |
| `DELETE` | `/api/books/{id}` | Delete a book that has never been lent |
| `GET` | `/api/members` | Search members: `search`, `activeOnly`, `page`, `pageSize` |
| `GET` | `/api/members/{id}` | One member, with loan tallies and remaining allowance |
| `GET` | `/api/members/{id}/loans` | That member's borrowing history |
| `POST` | `/api/members` | Issue a library card |
| `PUT` | `/api/members/{id}` | Update a member |
| `POST` | `/api/members/{id}/deactivate` | Suspend borrowing rights |
| `POST` | `/api/members/{id}/reactivate` | Restore them |
| `DELETE` | `/api/members/{id}` | Delete a member who never borrowed anything |
| `GET` | `/api/loans` | Search loans: `status`, `memberId`, `bookId`, `page`, `pageSize` |
| `GET` | `/api/loans/overdue` | Everything out and past due, soonest due first |
| `GET` | `/api/loans/{id}` | One loan |
| `POST` | `/api/loans` | Borrow a book |
| `POST` | `/api/loans/{id}/return` | Return it |
| `POST` | `/api/loans/{id}/renew` | Extend it |
| `GET` | `/health` | Liveness, including whether the database answers |

`src/P1.Api/P1.Api.http` walks the whole story end to end - catalogue, card, borrow, a second
borrow that gets refused, renew, return, return again - and can be run straight from Visual Studio
or the VS Code REST client.

## Running it

Needs the .NET 10 SDK and SQL Server LocalDB (both come with a normal Visual Studio install).

```bash
dotnet tool restore
dotnet ef database update -p src/P1.Infrastructure -s src/P1.Infrastructure
dotnet run --project src/P1.Api
```

Then open `https://localhost:7xxx/swagger` - the port is in
`src/P1.Api/Properties/launchSettings.json`, and the root path redirects there. In Development the
application migrates the database on startup and seeds a small library: twelve books, four members,
one loan in good time, one badly overdue, one already returned late.

## Database

Code-first, with migrations in `src/P1.Infrastructure/Persistence/Migrations`. `dotnet-ef` is
pinned as a local tool so everyone runs the same version.

Migrations are driven through the Infrastructure project, which carries a design-time context
factory. That keeps EF Core's design-time package out of the API project entirely:

```bash
dotnet ef migrations add <Name> -p src/P1.Infrastructure -s src/P1.Infrastructure -o Persistence/Migrations
dotnet ef database update -p src/P1.Infrastructure -s src/P1.Infrastructure
```

Set `P1_MIGRATIONS_CONNECTION` to point the tooling at a database other than the LocalDB default.

Schema notes:

- `Loans` restricts deletes on both foreign keys, so a book or member with history cannot be
  deleted out from under its loans.
- `Loan.RowVersion` is a SQL Server `rowversion`, so two librarians checking the same book in at
  once produce a concurrency conflict rather than a lost update.
- Timestamps are UTC throughout and round-trip through a value converter that re-attaches
  `DateTimeKind.Utc`, since `datetime2` does not store it.

## Tests

```bash
dotnet test
```

79 tests in two halves:

- **Unit tests** over the domain and the services, with the repositories substituted and a
  `FakeClock` standing in for the calendar. The clock is what makes overdue behaviour testable at
  all: a two-week overdue window is one line of setup rather than a two-week wait.
- **Integration tests** that start the whole application in memory and talk to a real LocalDB
  database (`P1Library_Tests`), dropped and rebuilt from the migrations on each run - so the
  migrations are under test too. A real database rather than the in-memory provider, because half
  of what matters here only exists in SQL Server: the filtered unique index, the restricted
  foreign keys, the rowversion.

CI runs the same commands on `windows-latest`, which ships with LocalDB.
