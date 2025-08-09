# P1 - Book Lending API

A book lending REST API built with ASP.NET Core and EF Core. Members borrow books, books
come back, and the interesting part is the rules in between: a book that is already on loan
cannot be borrowed again, members are capped at a fixed number of active loans, and every
loan carries a due date that turns into an overdue calculation.

## Stack

- C# / ASP.NET Core Web API (.NET 10)
- EF Core 10, code-first with migrations, against SQL Server LocalDB
- FluentValidation for request validation
- Swagger / OpenAPI for the interactive docs
- xUnit for unit and integration tests

## Layout

| Project | Responsibility |
| --- | --- |
| `src/P1.Domain` | Entities (`Book`, `Member`, `Loan`), lending policy, domain exceptions. No dependencies. |
| `src/P1.Application` | DTOs, service interfaces and implementations, persistence abstractions. |
| `src/P1.Infrastructure` | EF Core `DbContext`, entity configurations, migrations, repositories. |
| `src/P1.Api` | Controllers, DI composition root, middleware, OpenAPI. |
| `tests/P1.Tests` | Unit tests over the services, integration tests over the HTTP surface. |

Dependencies point inwards: `Api -> Application -> Domain` and `Infrastructure -> Application -> Domain`.
The API project references Infrastructure only as the composition root, so the application layer
never depends on EF Core.

## Database

Code-first against SQL Server LocalDB. `dotnet-ef` is pinned as a local tool, so a fresh clone
only needs `dotnet tool restore`.

Migrations live in `src/P1.Infrastructure/Persistence/Migrations` and are driven through the
Infrastructure project, which carries a design-time context factory. That keeps the EF Core
design-time package out of the API project entirely:

```bash
dotnet tool restore
dotnet ef database update -p src/P1.Infrastructure -s src/P1.Infrastructure
dotnet ef migrations add <Name> -p src/P1.Infrastructure -s src/P1.Infrastructure -o Persistence/Migrations
```

Set `P1_MIGRATIONS_CONNECTION` to point the tooling at a database other than the LocalDB default.

## Running it

```bash
dotnet build
dotnet run --project src/P1.Api
```
