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
