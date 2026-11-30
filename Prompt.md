# AI Prompt Log

I wrote the application code myself. This file lists every prompt I gave an AI assistant during the assessment, in order, with what I used and what I decided.

Before the build, I used AI (Claude and Gemini) to plan the work, review my reading of the requirements, and build a separate practice version so I understood what was expected. I then wrote this submission from scratch.

---

## 1. Project scaffold

**Tool:** Claude

**Prompt:**
> For the Credit Ledger Technical assessment I have decided to go with the Clean Architecture design pattern.
>
> Can I have a CLI command that will create the project scaffold. The scaffold must include a Prompt.md file that will be commited to the public Github Repo I will be sharing, include this prompt as the first one. The CreditLedger Assessment must have the following Layers
>
> API layer
> Infrastructure layer
> Core layer
> UI layer
> Testing Layer (Unit Tests & Integration Tests)
>
> I will proceed to add all class files as I continue to do the assessment.

**What I used:** the `dotnet` CLI commands that create the solution, the six projects, their references and NuGet packages.

**My decisions:**
- Clean architecture, so each layer has one responsibility and dependencies point inward, which lets me apply SOLID throughout.
- **Core:** domain model, business rules, validation and interfaces; no framework or database dependencies.
- **Infrastructure:** EF Core and SQL Server implementations of Core's interfaces.
- **Api:** the HTTP layer only.
- **UI:** the MVC viewer; it calls the API over HTTP and references no other project.
- **UnitTests / IntegrationTests:** business rules without a database; the concurrency fix against a real SQL Server.

---

## 2. Testing Prompt

**Tool:** Claude

**Prompt:**
> I will be using Claude to assist with writing the Unit and Integration tests. I will focus mostly on implementing the business logic of the solution. I will test against what I have written and for example the calculator for the balance to see if the result returned is the expected output.

**Follow-up prompt (after writing `BalanceCalculator`):**
> I have completed the Balance Calculator. You can run the unit test with these parameters and lets see if it gives green.

**What I used:** `tests/CreditLedger.UnitTests/Services/BalanceCalculatorTests.cs`, eight xUnit tests drafted by Claude against my `BalanceCalculator`.

| Test | Input | Expected |
| --- | --- | --- |
| Mixed positive and negative (required) | +50.00, -20.25, +100.00, -4.25 | 125.50 |
| Out-of-order `occurredAt` (required) | Same entries, shuffled times | 125.50 |
| Empty history (required) | No entries | 0.00 |
| Cents kept exact | 0.10 + 0.20 | 0.30 |
| Negative balance allowed | +25.00, -100.00 | -75.00 |
| Entry after `asOf` | 50.00 now, 999.00 one minute later | 50.00 |
| Entry exactly at `asOf` | 10.00 at `asOf` | 10.00 |
| Entry with a UTC offset | 13:30+02:00 (11:30 UTC) | Counted |

**Result:** `dotnet test`: total 8, failed 0, succeeded 8.

**My decisions:**
- I wrote the business logic; Claude wrote the test code.
- The expected values come from the brief's rules, not from reading my implementation, and I checked them by hand.

## 3. Ensuring No Duplicates

**Tool:** Claude 

**Prompt:**
> Is it possible to implement indempotency keys to fix the legacy bug of concurrent requests to mitigate for the duplicate adjustments issues? I am not sure on the implementation and how we can implement it on the solution. I know that these keys act as identifiers to avoid duplicating responses when a call is made concurrently.


**Result:**

Yes—implementing idempotency keys is the standard, production-grade way to eliminate duplicate adjustments under concurrent retries. In fact, you have two ways to implement them depending on whether you want to rely on a custom HTTP header (Idempotency-Key) or use the domain's existing externalAdjustmentId as a natural idempotency key.

1. Choosing the Right Idempotency Key Strategy

• Option A: Natural Domain Key (externalAdjustmentId) — Recommended for this Ledger
	• How it works: Upstream callers already pass a unique event identifier ("externalAdjustmentId": "adj-2026-0042"). Treating externalAdjustmentId itself as the idempotency key requires zero API contract changes for callers and works even if different retry workers send the same event without sharing an HTTP header.
  
• Option B: Transport Header (Idempotency-Key HTTP Header + Dedicated Table)
	• How it works: Callers send a unique Idempotency-Key header (usually a UUID) per logical operation. The API stores (IdempotencyKey, RequestHash, StatusCode, ResponseBody, CreatedAt) in a dedicated IdempotencyRecords table inside the same database transaction as the adjustment.
	• When to pick Option B: Best when endpoints trigger multi-step side effects or mutable state changes where the entity itself cannot act as the cached response.

**My decisions:**

I went with Option A because for this solution it is the most fitting one to implement.

---

## 4. Debugging LedgerService and fixing spelling

**Tool:** Claude

**Prompts:**
> Please have a look at LedgerService.cs, there is an error when creating adjustments. I cannot figure out what the issue is because I have initialised them in RecordAdjustmentRequest in AdjustmentContracts.cs

> You can go ahead and fix all the spelling mistakes

**What Claude found and changed:**
- `RecordAdjustmentAsync` took `RecordAdjustmentOutcome` (the result type) instead of `RecordAdjustmentRequest`, so none of the request properties existed. Fixed to `RecordAdjustmentRequest`.
- Renamed `OccuredAt` to `OccurredAt` across the contracts, the entity and the calculator, so the API matches the brief's `occurredAt` JSON field.
- Renamed the `customerid` parameter to `customerId` and reworded the 409 conflict message.

**My decisions:** I reviewed each change and kept the business logic as I wrote it.

---

## 5. MVC viewer (Task 3)

**Tool:** Claude

**Prompt:**
> Please crawl the project so far and lets see what needs to be done. I will hand over the UI task to you,

**What Claude built (in `CreditLedger.UI`):**
- `Services/ILedgerApiClient.cs` and `LedgerApiClient.cs`: a read-only typed `HttpClient` for the balance and adjustments endpoints.
- `Services/LedgerApiDtos.cs`: the UI's own copies of the response shapes, so the UI references no other project.
- `Models/BalanceLookupViewModel.cs`, the `Index` action in `HomeController`, and `Views/Home/Index.cshtml`.
- The API base address in `appsettings.json` and the client registration in `Program.cs`.

**My decisions:** I delegated the UI so I could spend my time on the business logic and the concurrency fix. The UI talks to the API over HTTP only, as the brief requires.
