# Book Lending API

A book lending REST API built with ASP.NET Core and EF Core. Members borrow books, books come back,
and the interesting part is the rules in between: a book that is already on loan cannot be borrowed
again, members are capped at a fixed number of open loans, and every loan carries a due date that
turns into an overdue calculation.

## Stack

C# / ASP.NET Core Web API (.NET 10), EF Core 10 code-first against SQL Server LocalDB,
FluentValidation, Swagger / OpenAPI, and xUnit v3 with NSubstitute and `WebApplicationFactory`.

## Layout

```
src/BookLending.Domain           entities, lending policy, domain exceptions - no dependencies at all
src/BookLending.Application      DTOs, services holding the rules, persistence abstractions, validators
src/BookLending.Infrastructure   EF Core DbContext, entity configurations, migrations, repositories
src/BookLending.Api              controllers, DI composition root, middleware, OpenAPI
tests/BookLending.Tests          unit tests over the services, integration tests over the HTTP surface
```

Dependencies point inwards. The API references Infrastructure only as the composition root, which is
what keeps the application layer free of EF Core, and the domain has no package references at all.

## Running it

Needs the .NET 10 SDK and SQL Server LocalDB (both come with a normal Visual Studio install).

```bash
dotnet tool restore
dotnet ef database update -p src/BookLending.Infrastructure -s src/BookLending.Infrastructure
dotnet run --project src/BookLending.Api
```

The root path redirects to Swagger, which lists every endpoint; the port is in
`src/BookLending.Api/Properties/launchSettings.json`. Routes are grouped under `/api/books`,
`/api/members` and `/api/loans`, with `/health` reporting whether the database answers.

In Development the application migrates the database on startup and seeds a small library: twelve
books, four members, one loan in good time, one badly overdue, one already returned late.
`src/BookLending.Api/BookLending.Api.http` walks the whole story end to end - catalogue, card, borrow,
a second borrow that gets refused, renew, return - and runs from Visual Studio or the VS Code REST
client.

## Tests

```bash
dotnet build BookLending.slnx
dotnet test BookLending.slnx
```

79 tests in two halves. The unit tests cover the domain and the services with the repositories
substituted and a fake clock standing in for the calendar, one test per lending rule. The integration
tests start the whole application in memory against a real LocalDB database, dropped and rebuilt from
the migrations on each run - a real database rather than the in-memory provider, because half of what
matters here only exists in SQL Server. Run `sqllocaldb start MSSQLLocalDB` first if the instance is
stopped.

## Worth knowing

- **The rules live in the middle layer.** A question about several records at once - may this member
  borrow, is this book out, are they at the cap - is answered in the service layer, because no single
  entity holds enough to answer it. A question a single loan can answer about itself - returning one
  that is already closed, renewing one that is overdue - is answered on the entity. Both surface as a
  409 carrying a machine-readable `code`, so clients branch on the code rather than the message.

- **Controllers hold no try/catch.** Services throw, and a single exception handler decides what each
  exception means over HTTP; errors come back as problem details with a `traceId`.

- **The database enforces the central rule too.** A unique index on `Loans(BookId)`, filtered to open
  loans, lets a book have any number of past loans but only one current one. The service check
  produces the good error message; the index is what holds when two requests arrive at the same
  instant, and the SQL error is translated back into the same domain error inside `SaveChangesAsync`.

- **Time is injected, never read from the wall clock.** That is what makes overdue behaviour testable:
  a two-week overdue window is a line of setup instead of a two-week wait. Everything is stored UTC,
  and part days count as whole days late - an hour late is a day late, the way a library charges for
  it.

- **Lending policy is configuration, not constants.** `MaxActiveLoansPerMember`, `LoanPeriodDays` and
  `MaxRenewals` live in `appsettings.json` and are validated at startup, so a nonsensical policy stops
  the application rather than producing strange loans hours later.

- **Package versions live in `Directory.Packages.props`.** A `PackageReference` in a csproj carries no
  `Version` attribute; adding one fails the restore. Warnings are errors, and XML documentation is
  generated, so a partly documented public method breaks the build.

- **Migrations use Infrastructure as both the project and the startup project**, which works because a
  design-time context factory lives there and keeps EF Core's design-time package out of the API:

  ```bash
  dotnet ef migrations add <Name> -p src/BookLending.Infrastructure -s src/BookLending.Infrastructure -o Persistence/Migrations
  ```
