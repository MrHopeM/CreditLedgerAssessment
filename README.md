# Credit Ledger

A customer credit ledger built for the OfferZen senior developer assessment: a Web API that records credit and debit adjustments and returns a balance, protection against duplicate submissions, and an MVC viewer that reads from the API.

## Stack

- C# on .NET 10, ASP.NET Core Web API and ASP.NET Core MVC
- SQL Server 2022 (Docker) with EF Core 10
- FluentValidation, xUnit, Testcontainers

## Solution layout

| Project | Responsibility |
| --- | --- |
| `src/CreditLedger.Core` | Domain entity, business rules, validation, service and interfaces. No framework or database references |
| `src/CreditLedger.Infrastructure` | EF Core `DbContext`, entity configuration, migrations and the SQL repository |
| `src/CreditLedger.Api` | HTTP endpoints, error handling and dependency injection |
| `src/CreditLedger.UI` | MVC viewer; calls the API over HTTP and references no other project |
| `tests/CreditLedger.UnitTests` | Balance calculation rules |
| `tests/CreditLedger.IntegrationTests` | API against a real SQL Server, including the concurrency test |

## Prerequisites

- .NET 10 SDK
- Docker Desktop (on Apple Silicon, enable "Use Rosetta for x86_64/amd64 emulation")

## Run locally

```bash
docker compose up -d                                              # SQL Server on localhost:1436
dotnet run --project src/CreditLedger.Api --launch-profile http   # http://localhost:5178, applies migrations
dotnet run --project src/CreditLedger.UI --launch-profile http    # http://localhost:5056
```

Send the requests in `requests.http` to add sample data, then look up `C00123` in the viewer.

The SQL password in `docker-compose.yml` and `appsettings.Development.json` is for local development only.

## Endpoints

| Method | Route | Responses |
| --- | --- | --- |
| `POST` | `/ledger/adjustments` | `201` created, `200` idempotent replay, `400` invalid, `409` id reused with a different customer or amount |
| `GET` | `/ledger/customers/{customerId}/balance` | `200` `{ customerId, balance, asOf }` |
| `GET` | `/ledger/customers/{customerId}/adjustments` | `200` newest first |

## Tests

```bash
dotnet test
```

Integration tests start their own SQL Server container through Testcontainers, so Docker must be running.

## Further reading

- `SOLUTION.md`: design, trade-offs, the duplicate-submission root cause and fix, and the .NET Framework 4.8 answer
- `Prompt.md`: the AI prompts used during the assessment
