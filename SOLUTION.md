# Solution notes

## Architecture

The solution follows clean architecture. Dependencies point inward: Api and Infrastructure depend on Core, and Core depends on nothing but FluentValidation.

- **Core** holds the `Adjustment` entity, its factory method and guards, `BalanceCalculator`, `LedgerService`, the request validator and the `IAdjustmentWriter` / `IAdjustmentReader` interfaces.
- **Infrastructure** implements those interfaces with EF Core and SQL Server.
- **Api** maps HTTP to service calls and service outcomes back to status codes.
- **UI** is a separate MVC app that calls the API through a typed `HttpClient`. It does not reference Core or the database.

### SOLID in the code

| Principle | Where |
| --- | --- |
| Single responsibility | Validator (input rules), `Adjustment.Create` (invariants), `LedgerService` (orchestration), `SqlAdjustmentRepository` (SQL), `LedgerController` (HTTP mapping) |
| Open/closed | New exception mappings are added in `GlobalExceptionHandler` without touching controllers; EF configurations are discovered with `ApplyConfigurationsFromAssembly` |
| Liskov substitution | Every `IAdjustmentWriter` reports duplicates as `PersistAdjustmentResult.AlreadyExists`, never as a provider-specific exception |
| Interface segregation | Separate `IAdjustmentWriter` and `IAdjustmentReader`; the UI's `ILedgerApiClient` is read-only |
| Dependency inversion | Core owns the interfaces and Infrastructure implements them; `TimeProvider` is injected for "now" |

## Money and time

- Amounts are `decimal` in C# and `decimal(18,2)` in SQL Server.
- Amounts with more than two decimal places are rejected with `400` rather than rounded, because silently changing a financial value hides errors in the caller. Zero amounts are rejected; negative amounts are debits and negative balances are allowed.
- `occurredAt` is accepted as an ISO 8601 `DateTimeOffset` and stored in UTC. `asOf` comes from the injected `TimeProvider`.
- The balance only includes adjustments with `occurredAt <= asOf`.

## Task 2: duplicate submissions

### Root cause

The legacy write path checked for an existing `externalAdjustmentId` with a `SELECT`, then ran an `INSERT` as a separate step. Two requests arriving within milliseconds (a double click or a client retry) could both run the `SELECT` before either inserted, both see no row and both insert. There was no unique constraint, so the database accepted both, and both callers received `200 OK`, which matches the ops log.

### Fix

- A unique index `UX_Adjustments_ExternalAdjustmentId` makes SQL Server reject every insert after the first, atomically, across all threads and server instances.
- `SqlAdjustmentRepository.TryAddAsync` still checks first as a cheap fast path for ordinary retries, then inserts. If SQL Server raises error 2601 or 2627, the request lost the race: the repository detaches the failed entity, reads the winning row and returns `AlreadyExists`.
- `LedgerService` compares the stored row with the request. If the customer and amount match, the request is a genuine retry and the API returns `200` with the original adjustment. If they differ, the id was reused for a different adjustment and the API returns `409`.
- Only customer and amount are compared, because the brief's own retry sample changes the reason and the timestamp.

An application-level lock was not used because it only protects a single process. A serializable transaction would also work but adds blocking and still benefits from the constraint.

`PostAdjustment_NearSimultaneousDuplicateSubmissions_PersistsOnlyOnce` sends 20 identical requests at the same moment against a real SQL Server and asserts one `201`, nineteen `200`s, one stored row and a balance of 120.00.

The unique index was added from the start, so the repository does not contain a failing "before" version to demonstrate.

### Existing data that already contains duplicates

The unique index cannot be created while duplicates exist. For an existing database:

- Assume the earliest row (lowest `CreatedAt`, then `Id`) for each `externalAdjustmentId` is the legitimate one.
- Report all duplicate groups first. Groups whose rows differ in customer or amount are not resolved automatically; Finance Ops reviews them.
- Move, rather than delete, the extra rows into a quarantine table so the audit trail is kept, then create the index.
- Removing duplicates changes customer balances, so Finance Ops signs off before this runs in production.

## Trade-offs and what I left out

- **Balance query:** the repository sums in SQL (`SUM` filtered by customer and `asOf`), which scales well. `BalanceCalculator` holds the same rule as a pure function for unit testing. The cost is that the rule exists in two places.
- **Validation:** FluentValidation returns field-level `400` errors; the entity guards are a second line of defence and are mapped to `400` by the exception handler.
- **Migrations at startup** run only in Development. Production would apply them from the release pipeline.
- **Timestamps** are returned as `+00:00`, which is valid ISO 8601 UTC; a converter could format them with `Z` to match the brief's examples exactly.
- **Not built:** authentication, pagination, balance snapshots, caching, rate limiting and containerising the API. Adjustments are append-only; corrections are new reversing adjustments.

## Running on .NET Framework 4.8

ASP.NET Core does not run on .NET Framework, so the API and viewer would move to ASP.NET Web API 2 and MVC 5 hosted on IIS, with `Global.asax` or OWIN startup instead of `Program.cs`. The built-in dependency injection would be replaced by a container such as Autofac, EF Core by EF6 or Dapper, `appsettings.json` by `web.config`, and System.Text.Json by Newtonsoft.Json. Core has no framework dependencies, so it could target `netstandard2.0` and be shared, using the `Microsoft.Bcl.TimeProvider` package for `TimeProvider`. The SQL schema and the unique-index fix stay the same.

## Assumptions

- The empty second bullet in the brief's stack list was meant to be ASP.NET Core Web API.
- Customer master data lives elsewhere, so an unknown customer has a balance of 0.00.

## Running locally on Windows

These steps assume Windows 10 or 11 and use PowerShell. Each step lists what you should see before moving on.

### 1. Install the prerequisites

| Tool | Notes |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | Check with `dotnet --version`, which should print `10.x` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Use the WSL 2 backend and **Linux containers** (the default). Docker Desktop must be running before step 3 |
| [Git](https://git-scm.com/download/win) | To clone the repository |
| Visual Studio 2026, Rider, or VS Code | Optional. Everything below also works from a terminal |

### 2. Clone the repository

```powershell
git clone https://github.com/MrHopeM/CreditLedgerAssessment.git
cd CreditLedgerAssessment
```

### 3. Start SQL Server in Docker

```powershell
docker compose up -d
docker ps
```

`docker ps` should list `creditledger-assessment-sql` with port `0.0.0.0:1436->1433/tcp`. SQL Server takes 10 to 30 seconds to become ready on first start. To watch it come up:

```powershell
docker logs -f creditledger-assessment-sql
```

Wait for `SQL Server is now ready for client connections`, then press `Ctrl+C`. The container keeps running.

### 4. Run the API (terminal 1)

```powershell
dotnet run --project src/CreditLedger.Api --launch-profile http
```

Wait for `Now listening on: http://localhost:5178`. In Development the API applies the EF Core migration on startup, so the `CreditLedger` database and the `Adjustments` table with its unique index are created automatically. You don't need to run `dotnet ef`.

### 5. Run the UI (terminal 2)

Open a second PowerShell window in the same folder:

```powershell
dotnet run --project src/CreditLedger.UI --launch-profile http
```

Wait for `Now listening on: http://localhost:5056`.

### 6. Seed some data (terminal 3)

In Windows PowerShell 5.1, `curl` is an alias for `Invoke-WebRequest`, so these examples use `Invoke-RestMethod` instead:

```powershell
$api = "http://localhost:5178/ledger/adjustments"

Invoke-RestMethod -Method Post -Uri $api -ContentType "application/json" -Body '{"externalAdjustmentId":"adj-2026-0001","customerId":"C00123","amount":300.00,"reason":"Return","occurredAt":"2026-11-12T10:30:00Z","notes":"RMA-441"}'

Invoke-RestMethod -Method Post -Uri $api -ContentType "application/json" -Body '{"externalAdjustmentId":"adj-2026-0002","customerId":"C00123","amount":-24.50,"reason":"Service fee","occurredAt":"2026-11-13T08:00:00Z"}'
```

If you prefer, `requests.http` in the repository root contains the same calls. Visual Studio, Rider and the VS Code REST Client extension can all run them.

### 7. See it working

1. Open http://localhost:5056 and look up `C00123`. The balance should be **275.50**, with both adjustments listed.
2. Check the balance from the API directly:
   ```powershell
   Invoke-RestMethod "http://localhost:5178/ledger/customers/C00123/balance"
   ```
3. Check idempotency by running the first seed command again. The status should be **200** and the response should be the original adjustment. No second row is written and the balance stays at 275.50. To see the status code:
   ```powershell
   (Invoke-WebRequest -Method Post -Uri $api -ContentType "application/json" -UseBasicParsing -Body '{"externalAdjustmentId":"adj-2026-0001","customerId":"C00123","amount":300.00,"reason":"Return","occurredAt":"2026-11-12T10:30:00Z"}').StatusCode
   ```
4. Check the conflict case by sending the same `externalAdjustmentId` with a different amount. The API returns **409 Conflict** (PowerShell raises it as an error).

### 8. Run the tests

Docker Desktop must be running, because the integration tests start their own throwaway SQL Server container through Testcontainers:

```powershell
dotnet test
```

Expect **15 passed** (8 unit, 7 integration). The first run takes longer while the SQL Server image is pulled. Red `DbUpdateException ... duplicate key` lines in the output are expected: they come from the concurrency test, where 19 of 20 parallel inserts are rejected by the unique index.

### Running from Visual Studio instead

1. Open `CreditLedger.slnx`.
2. Right-click the solution, choose **Configure Startup Projects**, then **Multiple startup projects**, and set `CreditLedger.Api` and `CreditLedger.UI` to **Start**.
3. Choose the `http` launch profile for both, then press **F5**.
4. Run the tests from **Test Explorer**.

Step 3 (Docker) is still needed first.

### Troubleshooting

| Symptom | Fix |
|---|---|
| `docker compose` fails with "cannot connect to the Docker daemon" | Start Docker Desktop and wait until it reports "Engine running" |
| The SQL container exits straight away | Run `docker logs creditledger-assessment-sql`. Give Docker Desktop at least 2 GB of memory (Settings, then Resources) |
| Port 1436 is already in use | Change the left-hand port in `docker-compose.yml` (for example `1437:1433`) and the matching port in `src/CreditLedger.Api/appsettings.Development.json` |
| The API fails at startup with a login or network error | SQL Server isn't ready yet. Wait for the "ready for client connections" log line and restart the API |
| The UI shows "The ledger service is unavailable" | The API isn't running on port 5178. Check terminal 1 |
| You used the `https` profile and the browser warns about the certificate | Run `dotnet dev-certs https --trust` once, or use the `http` profile as shown above |
| Windows on ARM | Works, but SQL Server runs under x64 emulation (`platform: linux/amd64` in the compose file), so startup is slower |

### Clean up

```powershell
docker compose down      # stops the container and keeps the data
docker compose down -v   # also deletes the database volume
```

The password `Password@1` in `docker-compose.yml` and `appsettings.Development.json` is for local development only. A real deployment would use a secret store such as user secrets or Azure Key Vault.
