Book Lending API

A book lending REST API built with ASP.NET Core and EF Core. Members borrow books, books come back,
and the interesting part is the rules in between: a book that is already on loan cannot be borrowed
again, members are capped at a fixed number of open loans, and every loan carries a due date that
turns into an overdue calculation.

The point of the project is the middle layer. Anything can expose a table over HTTP; this one has to
answer questions like "may this member take this book today" that no single record can answer on its
own.

## Stack

- C# / ASP.NET Core Web API (.NET 10)
- EF Core 10, code-first with migrations, against SQL Server LocalDB
- FluentValidation for request validation
- Swagger / OpenAPI for the interactive docs
- xUnit v3, NSubstitute and `WebApplicationFactory` for the tests

## Layout

```
BookLending.slnx
├─ src/BookLending.Domain           entities, lending policy, domain exceptions - no dependencies at all
├─ src/BookLending.Application      DTOs, services holding the rules, persistence abstractions, validators
├─ src/BookLending.Infrastructure   EF Core DbContext, entity configurations, migrations, repositories
├─ src/BookLending.Api              controllers, DI composition root, middleware, OpenAPI
└─ tests/BookLending.Tests          unit tests over the services, integration tests over the HTTP surface
```

Dependencies point inwards:

```
  Api ─────────────► Application ─────────────► Domain
   │                      ▲
   └──► Infrastructure ───┘
```

The API references Infrastructure only as the composition root, which is what keeps the application
layer free of EF Core. `BookLending.Domain` has no package references whatsoever, so the rules of the domain
cannot quietly acquire a dependency on a database or a web framework.

## The domain

Three entities. `Book` and `Member` are records of fact; `Loan` is the one with behaviour, because it
is the one that can be late.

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

Where a rule lives is deliberate:

- A question about **several records at once** - may this member borrow, is this book out, are they at
  the cap - is answered in the **service layer**, because no single entity holds enough to answer it.
- A question a **single loan can answer about itself** - returning a loan that is already closed,
  renewing one that is overdue - is answered on the **entity**.

Both kinds surface as `BusinessRuleViolationException` and become a 409 carrying the code above.
Clients branch on the code, not on the message, so those strings are part of the API contract.

Two things are worth calling out:

- **Overdue counts part days as whole days.** An hour late is a day late, which is how a library
  charges for it. A returned loan keeps reporting how late it *was*, measured at its return, rather
  than forgetting once the book is back on the shelf.
- **The database enforces the central rule too.** `UX_Loans_ActiveBook` is a unique index on
  `Loans(BookId)` filtered to `WHERE ReturnedAtUtc IS NULL`, so a book may have any number of past
  loans but only one open one. The service check produces the good error message; the index is what
  holds when two requests arrive at the same instant. `UniqueIndexViolationTranslator` turns the
  resulting SQL error back into the same `book_already_on_loan` domain exception inside
  `SaveChangesAsync`, so both paths look identical from outside - and SQL Server error numbers never
  leave the persistence layer.

Time is injected rather than read from the wall clock. `IClock` has one real implementation and one
fake, which is what makes overdue behaviour testable: a two-week overdue window is a line of setup
instead of a two-week wait. Everything is stored UTC.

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

Errors come back as problem details with a machine-readable `code` and a `traceId`. Controllers hold
no try/catch: services throw, and a single `IExceptionHandler` decides what each exception means over
HTTP.

`src/BookLending.Api/BookLending.Api.http` walks the whole story end to end - catalogue, card, borrow, a second borrow
that gets refused, renew, return, return again - and can be run straight from Visual Studio or the
VS Code REST client.

## Running it

Needs the .NET 10 SDK and SQL Server LocalDB (both come with a normal Visual Studio install).

```bash
dotnet tool restore
dotnet ef database update -p src/BookLending.Infrastructure -s src/BookLending.Infrastructure
dotnet run --project src/BookLending.Api
```

Then open `https://localhost:7xxx/swagger` - the port is in
`src/BookLending.Api/Properties/launchSettings.json`, and the root path redirects there. In Development the
application migrates the database on startup and seeds a small library: twelve books, four members,
one loan in good time, one badly overdue, one already returned late.

## Database

Code-first, with migrations in `src/BookLending.Infrastructure/Persistence/Migrations`. `dotnet-ef` is pinned
as a local tool so everyone runs the same version.

Migrations are driven with **Infrastructure as both the project and the startup project**, which
works because a design-time context factory lives there. That keeps EF Core's design-time package out
of the API project entirely - passing `-s src/BookLending.Api` will fail, by design:

```bash
dotnet ef migrations add <Name> -p src/BookLending.Infrastructure -s src/BookLending.Infrastructure -o Persistence/Migrations
dotnet ef database update -p src/BookLending.Infrastructure -s src/BookLending.Infrastructure
```

Set `BOOKLENDING_MIGRATIONS_CONNECTION` to point the tooling at a database other than the LocalDB default, and
`sqllocaldb start MSSQLLocalDB` if the instance is stopped.

Schema notes:

- `Loans` restricts deletes on both foreign keys, so a book or member with history cannot be deleted
  out from under its loans.
- `Loan.RowVersion` is a SQL Server `rowversion`, so two librarians checking the same book in at once
  produce a concurrency conflict rather than a lost update.
- Timestamps round-trip through a value converter that re-attaches `DateTimeKind.Utc`, since
  `datetime2` does not store it and the API would otherwise hand clients times with no zone.

## Tests

```bash
dotnet build BookLending.slnx
dotnet test BookLending.slnx
```

79 tests in two halves:

- **Unit tests** over the domain and the services, with the repositories substituted and a `FakeClock`
  standing in for the calendar. One test per lending rule, and no database in sight.
- **Integration tests** that start the whole application in memory and talk to a real LocalDB database
  (`BookLendingDb_Tests`), dropped and rebuilt from the migrations on each run - so the migrations are
  under test too. A real database rather than the in-memory provider, because half of what matters
  here only exists in SQL Server: the filtered unique index, the restricted foreign keys, the
  rowversion. They share one collection and run non-parallel, and the database is emptied before each
  test.

Filters match the fully qualified name:

```bash
dotnet test BookLending.slnx --filter "LoanTests"
dotnet test BookLending.slnx --filter "ABookCanBeBorrowedAndReturned"
dotnet test BookLending.slnx --filter "FullyQualifiedName~BookLending.Tests.Domain"
```

CI runs the same build and test commands on `windows-latest`, which ships with LocalDB, so the
integration tests run there rather than being quietly skipped.

## Conventions

A few of these are enforced by the build rather than by review, so they are worth knowing before the
first compile error:

- **Central package management.** Versions live in `Directory.Packages.props`; a `PackageReference`
  in a csproj carries no `Version` attribute, and adding one fails the restore.
- **Warnings are errors, and XML documentation is generated.** A *partly* documented public method
  breaks the build (CS1573) - document every parameter or none. Undocumented members are fine; CS1591
  is suppressed.
- **`dotnet test` needs the runner opt-in in `global.json`.** xUnit v3 runs on
  Microsoft.Testing.Platform, which the .NET 10 SDK only uses when `"test": { "runner":
  "Microsoft.Testing.Platform" }` is present.
- **Tests pass the xUnit cancellation token.** `Cancellation.Token` goes into anything under test that
  accepts one; the xUnit1051 analyzer is an error here.
- **Test ISBNs need valid check digits.** `Isbn.IsValid` verifies the checksum rather than the shape,
  so an invented ISBN in a test or in seed data is rejected with a 400.
- **Tests around due dates need margin.** Because part days round up, a loan arranged to be exactly N
  days overdue flips between N and N+1 depending on how long the arrangement took; the helper backs
  off an extra hour for this reason.

Two EF Core query shapes are load-bearing and easy to undo by accident:

- **Order and page before projecting.** `BookRepository.SearchAsync` filters, counts, orders,
  `Skip`/`Take`s, and only then projects into `BookWithAvailability`. Ordering after the projection
  does not translate.
- **Share projections as `Expression<Func<...>>`, not method calls.** `MemberRepository.ProjectCounts`
  hands back an expression so its three subquery counts can be reused by both the list and the detail
  query; a plain static method called inside `Select` cannot be translated.

Repository interfaces are named after the questions the rules ask - `HasOverdueLoansAsync`,
`CountActiveLoansAsync` - rather than being a generic `Get`/`Add`/`Update` wrapper over the context.
`LibraryDbContext` is itself the unit of work, and both interfaces resolve to the same scoped
instance.
