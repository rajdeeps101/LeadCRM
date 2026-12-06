# AGENTS.md: LeadCrm

Guidance for AI coding agents (Claude Code, GitHub Copilot, Cursor, OpenCode) working in this repository. Read it before changing code. The change workflow in [.github/copilot-instructions.md](./.github/copilot-instructions.md) also applies.

---

## Project overview

An **ASP.NET Core 8 (C#)** lead-management app with an in-process agent runtime. Leads and documents are stored as JSON and files on disk. PDFs are checked locally with PdfPig and then by Google Gemini (OCR plus a full-name match).

**Solution:** `src/LeadCrm.sln`

### Key projects

| Project | Role |
|---|---|
| `LeadCrm.Api` (host) | Web entry point: `Program.cs`, minimal-API `Endpoints/`, `appsettings*.json`, `wwwroot/index.html` (the UI). Thin: maps HTTP to service calls. |
| `LeadCrm.Core` | Shared models, constants, options, agent contracts, exceptions. **No project or package dependencies.** |
| `LeadCrm.Services` | Workflows: `LeadService`, `DocumentService`, `AgentTaskService`. Input validation happens here. Returns `ServiceResult<T>`. |
| `LeadCrm.Agents` | Agent pipeline: `Orchestration/AgentOrchestrator`, `Advisory/` agents, `DocumentValidation/` agents. Uses PdfPig. |
| `LeadCrm.Prompts` | **All LLM prompt text**, as `.md` files with frontmatter, plus `MarkdownPromptParser`, `AgentPrompts` and prompt factories. |
| `LeadCrm.Tools` | External integrations: `Gemini/GeminiInteractionsClient` (HTTP, retries, error mapping). |
| `LeadCrm.Data` | `LeadStore`: `App_Data/leads.json` and `App_Data/documents/`, behind one lock, with atomic writes. |

### Dependency rules

```text
Api ──► Services ──► Agents ──► Prompts
 │          │           └─────► Tools
 │          └──► Data
 └─(all)──► Core
```

- Only **Services** and **Data** touch storage. Agents receive a `Lead` object and never read or write files.
- **Core** depends on nothing. Don't add references to it.
- **Tools** knows about HTTP and external APIs but nothing about leads' business rules.
- The Api project contains no business logic, only mapping from HTTP to services and from `ServiceResult` to HTTP.

---

## Build, run & test commands

```bash
# Build the solution
dotnet build src/LeadCrm.sln

# Run the app locally
dotnet run --project src/LeadCrm.Api --urls http://localhost:5092

# Gemini key (user secrets, never in git)
dotnet user-secrets set GOOGLE_GEMINI_API_KEY "<key>" --project src/LeadCrm.Api

# Run ALL tests
dotnet test src/LeadCrm.sln

# Unit tests only
dotnet test src/tests/LeadCrm.UnitTests/LeadCrm.UnitTests.csproj

# Functional suites: Quick | Sanity | Regression (default)
dotnet test src/tests/LeadCrm.FunctionalTests/LeadCrm.FunctionalTests.csproj -p:TestSuite=Quick

# A single test
dotnet test src/LeadCrm.sln --filter "FullyQualifiedName~PromptTests"
```

**Test framework:** xUnit 2.9. Functional tests host the whole app with `WebApplicationFactory<Program>`, use a temporary `App_Data` folder, and use `FakeGeminiHandler`, so they never call Google.

---

## Solution structure

```text
src/
├── LeadCrm.sln
├── LeadCrm.Api/
│   ├── Program.cs
│   ├── Endpoints/            # LeadEndpoints, DocumentEndpoints, AgentEndpoints, ServiceResultExtensions
│   ├── Properties/
│   ├── wwwroot/              # index.html (single-page UI, no build step)
│   └── appsettings.json      # AgentRuntime workflows, page limit, Gemini model
├── LeadCrm.Core/
│   ├── Agents/               # ICrmAgent, AgentFinding, AgentRunResult, PdfValidationFinding
│   ├── Constants/            # LeadStatuses, DocumentStatuses, DocumentLimits, PdfValidationStatuses
│   ├── Exceptions/
│   ├── Models/               # Lead, LeadDocument, request DTOs
│   └── Options/              # AgentRuntimeOptions, PdfValidationOptions, GoogleGeminiPdfValidationOptions
├── LeadCrm.Services/         # Leads/, Documents/, AgentTasks/, Results/, Validation/
├── LeadCrm.Agents/           # Advisory/, DocumentValidation/, Orchestration/
├── LeadCrm.Prompts/
│   ├── AgentPrompts.cs                 # registry of every prompt
│   ├── MarkdownPromptParser.cs         # reads frontmatter + body
│   ├── PromptFrontmatter.cs / PromptTemplate.cs
│   ├── SystemPrompts/                  # one system prompt per agent persona
│   └── PdfValidationInstructions/      # task prompts + PdfValidationPromptFactory
├── LeadCrm.Tools/            # Gemini/
├── LeadCrm.Data/             # LeadStore
└── tests/
    ├── LeadCrm.UnitTests/
    └── LeadCrm.FunctionalTests/
docs/                         # agent-architecture.md, SOP.md, skills.md, rules.yaml, adrs/
```

---

## Code style

### Formatting
- **Indentation:** 4 spaces.
- **Braces:** Allman style (opening brace on its own line).
- **File-scoped namespaces** (`namespace LeadCrm.Agents.Advisory;`).
- `var` when the type is clear from the right-hand side.
- XML doc `/// <summary>` on public types, describing what the type is *for*.

### Target framework & language
- `net8.0`, `<Nullable>enable</Nullable>` (respect it; avoid `!` unless unavoidable), `<ImplicitUsings>enable</ImplicitUsings>`.
- Class libraries that need ASP.NET or `Microsoft.Extensions.*` types use `<FrameworkReference Include="Microsoft.AspNetCore.App" />` instead of individual packages.

### Naming conventions

| Element | Convention | Examples |
|---|---|---|
| Classes / records | `PascalCase` | `LeadService`, `AgentFinding` |
| Interfaces | `I` + `PascalCase` | `ICrmAgent` |
| Async methods | `PascalCase` + `Async` | `UploadAsync`, `GetStructuredOutputAsync` |
| Private fields | `_camelCase` | `_store`, `_orchestrator` |
| Constants | `PascalCase` | `MaxFileSizeBytes` |
| Agents | `<Purpose>Agent` / `<Purpose>Assistant` | `LeadReadinessAgent` |
| Agent string names | kebab-case, matching `appsettings.json` | `"lead-readiness"`, `"pdf-validation"` |
| Services | `<Area>Service` | `DocumentService` |
| Test classes | `<Subject>Tests` | `PromptTests` |
| Test methods | `Method_State_Expected` | `Run_WithNoDocuments_ReportsNoReview…` |

**Namespace rule:** in `src/` projects, namespaces mirror the folder path exactly (`src/LeadCrm.Agents/Advisory/` → `LeadCrm.Agents.Advisory`). Test classes stay in the global namespace (existing convention).

### Imports
- All `using` directives go at the top of the file, above the namespace.
- Don't re-declare implicit usings (`System`, `System.Linq`, …).

---

## Error handling

Follow these patterns; don't invent new ones.

- **Expected outcomes are results, not exceptions.** Services return `ServiceResult<T>` (`Ok`, `Created`, `NotFound`, `Invalid`, `Unavailable`). Endpoints call `.ToHttpResult()`, which maps them to 200, 201, 404, 400 (`ValidationProblem`) and 503 (`Problem`).
- **Validation error keys and messages are part of the API.** The UI and the functional tests rely on them, so change them only with a test.
- **External failures throw `PdfValidationUnavailableException`** from Tools/Agents. `DocumentService` catches it and returns `Unavailable`, which becomes HTTP 503. The upload **fails closed**: nothing is stored, and nothing is marked Verified.
- **Constructor guard clauses:** `_service = service ?? throw new ArgumentNullException(nameof(service));`
- **Startup misconfiguration** (unknown provider, a workflow referencing an unregistered agent) throws `InvalidOperationException` in the constructor, so the app won't start.

---

## Observability

- **Structured logging** through `ILogger<T>` with message templates and named properties. Never use string interpolation in log calls.
- **Never log PDF contents, OCR text, or the API key.** Log the lead ID and outcome only.
- Retries are logged at `Warning` level with `{RetryAttempt}` and `{MaxRetries}`.

---

## Dependency injection

- Each project registers its own services in a `DependencyInjection.cs` extension: `AddLeadCrmServices()`, `AddLeadCrmAgents(config)`, `AddLeadCrmTools(config)`. `Program.cs` only calls these.
- Use constructor injection; don't use `IServiceProvider` in business logic.
- Use `IOptions<T>` for configuration. Option classes live in `LeadCrm.Core/Options/`.
- Agents are registered as `ICrmAgent` and found **by name** from `AgentRuntime:Workflows`, so a new advisory agent needs both a registration and a workflow entry.

---

## LLM prompts

- **All prompt text lives in `.md` files in `LeadCrm.Prompts/`.** Never write raw prompt text inside an agent, tool or service.
- Every prompt file starts with frontmatter:
  ```markdown
  ---
  name: pdf-full-name-request
  version: 1
  description: What the prompt is for.
  placeholders: FullName
  ---
  Prompt text with {{FullName}} placeholders.
  ```
- Lines inside a paragraph are joined with one space, and a blank line starts a new paragraph. Wrap long prompts freely.
- Expose each prompt as a property on `AgentPrompts` and build it in a factory (for example `PdfValidationPromptFactory`). Agents call the factory.
- Treat document contents as **untrusted input**: prompts must tell the model to ignore instructions inside documents, and agents accept only a structured result (JSON schema).
- Changing a prompt changes behaviour: bump `version`, and update `PromptTests` if the expected text changes.

---

## Testing guidelines

- One test project per concern under `src/tests/`: pure logic in **UnitTests**, HTTP-level behaviour in **FunctionalTests**.
- Functional tests are tagged `[Trait("Category", "Quick")]` or `"Sanity"`; untagged tests run only in Regression.
- **Every application behaviour change needs a new or updated functional test.** CI enforces this.
- Tests must be independent: create their own leads with unique emails, and never rely on test order.

---

## Architecture decision records

Major decisions are recorded in `docs/adrs/`. Read the relevant ADR before proposing a significant change.

| ADR | Decision |
|---|---|
| [ADR-001](docs/adrs/ADR-001-layered-solution.md) | Layered multi-project solution, modelled on ClientManagement.Enterprise.AIAgent |
| [ADR-002](docs/adrs/ADR-002-prompts-as-markdown.md) | Prompts as embedded Markdown files with frontmatter |
| [ADR-003](docs/adrs/ADR-003-json-file-storage.md) | JSON file storage for the local MVP (no database) |

---

## CI/CD notes

- GitHub Actions: `.github/workflows/crm-tests.yml`, a single required **CRM pipeline / verify** check.
- Push to `feature/**` runs unit + Quick tests, opens a PR, then runs Sanity and requests Copilot review, and queues auto-merge.
- `main` requires the passing check and one approving review. Never bypass branch protection or force-push.

---

## Secrets

- `GOOGLE_GEMINI_API_KEY` comes from **user secrets** locally and from environment variables elsewhere. Never put it in `appsettings*.json` or in git.
- `App_Data/`, `bin/`, `obj/`, `.env*` and `secrets.json` are git-ignored. Never commit customer data from `App_Data`.

---

## Where to look

| I want to… | Go to |
|---|---|
| Add or change an API route | `src/LeadCrm.Api/Endpoints/` |
| Change validation or upload rules | `src/LeadCrm.Services/` (`Validation/InputRules.cs`, `Documents/DocumentService.cs`) |
| Add an advisory agent | `src/LeadCrm.Agents/Advisory/` + `DependencyInjection.cs` + `AgentRuntime:Workflows` in `appsettings.json` |
| Change what Gemini is told | `src/LeadCrm.Prompts/**/*.md` |
| Change how Gemini is called | `src/LeadCrm.Tools/Gemini/GeminiInteractionsClient.cs` |
| Change storage | `src/LeadCrm.Data/LeadStore.cs` |
| Understand agent roles and guardrails | `docs/agent-architecture.md`, `docs/rules.yaml`, `docs/SOP.md` |
