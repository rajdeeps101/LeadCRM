# Lead CRM

A small ASP.NET Core 8 lead-management app with a browser interface and JSON-file persistence. It uses PdfPig for local PDF structure validation and Google Gemini for PDF OCR and full-name comparison; other storage is file-based and requires no database server.

The solution is split into layered projects under `src/`, following the same layout as `ClientManagement.Enterprise.AIAgent`. See [AGENTS.md](./AGENTS.md) for the full guide.

## Project layout

```text
src/
├── LeadCrm.sln
├── LeadCrm.Api/          # Web host: Program.cs, Endpoints/, appsettings, wwwroot/index.html (the UI)
├── LeadCrm.Core/         # Shared models, constants, options, agent contracts. No dependencies.
├── LeadCrm.Services/     # Lead, document and agent-task workflows (validation lives here)
├── LeadCrm.Agents/       # Orchestrator + agents (Advisory/, DocumentValidation/, Orchestration/)
├── LeadCrm.Prompts/      # LLM prompts as .md files, MarkdownPromptParser, AgentPrompts, factories
├── LeadCrm.Tools/        # External integrations: Gemini/GeminiInteractionsClient
├── LeadCrm.Data/         # LeadStore: App_Data/leads.json + App_Data/documents/
└── tests/
    ├── LeadCrm.UnitTests/        # Pure agent and prompt logic
    └── LeadCrm.FunctionalTests/  # Hosts the whole app with a fake Gemini
docs/                     # Agent architecture, SOP, skills, rules.yaml, ADRs
```

A request flows **Api → Services → Agents → Prompts / Tools**, and only Services and Data touch storage.

## Run

From the repository root:

```sh
dotnet run --project src/LeadCrm.Api --urls http://localhost:5092
```

Open <http://localhost:5092>. Add an optional PDF, JPG, or PNG document while creating a lead. Lead data is stored in `src/LeadCrm.Api/App_Data/leads.json`.
Uploaded documents are stored outside the public web root in `src/LeadCrm.Api/App_Data/documents` and are limited to PDF, JPG, and PNG files up to 10 MB. PdfPig checks PDF structure and page count locally; structurally invalid PDFs are rejected. PDFs of up to 10 pages are sent directly to the Google Gemini Interactions API for OCR and comparison against the lead's first and last name. The upload UI asks for confirmation before sending a PDF. A full-name match automatically marks the PDF Verified; mismatches, encrypted PDFs, and PDFs over the page limit remain Pending for human review. JPG and PNG uploads remain Pending for human review. Do not upload documents to Google Gemini unless external processing is authorized.
The project pins a PdfPig prerelease because a stable package version was not available when the dependency was selected.

Set the key locally with ASP.NET Core User Secrets before uploading PDFs:

```sh
dotnet user-secrets set GOOGLE_GEMINI_API_KEY "your-gemini-api-key" --project src/LeadCrm.Api
```

The secret is not stored in the codebase. The model defaults to `gemini-3.6-flash` and can be changed in `AgentRuntime:PdfValidation:GoogleGemini:Model`. PDF OCR uses Google's Interactions API with interaction storage disabled. If the key is missing or Google Gemini cannot validate a PDF, the upload returns an error and does not mark the file Verified.

## Prompts

Prompt text lives in Markdown files in `src/LeadCrm.Prompts/`, never in C# code:

- `SystemPrompts/PdfFullNameVerification.md`: the system instruction for Gemini.
- `PdfValidationInstructions/FullNameRequest.md`: the user message, with a `{{FullName}}` placeholder.

Each file starts with a `---` frontmatter block (`name`, `version`, `description`, optional `placeholders`). Wrapped lines inside a paragraph are joined with a space, so you can format prompts for readability. The files are embedded in the assembly and loaded through `AgentPrompts`; `PdfValidationPromptFactory` fills the placeholders. To add a prompt, add a `.md` file and a property on `AgentPrompts`.

## Automated tests

```sh
dotnet test src/tests/LeadCrm.UnitTests/LeadCrm.UnitTests.csproj
dotnet test src/tests/LeadCrm.FunctionalTests/LeadCrm.FunctionalTests.csproj -p:TestSuite=Quick
dotnet test src/tests/LeadCrm.FunctionalTests/LeadCrm.FunctionalTests.csproj -p:TestSuite=Sanity
dotnet test src/tests/LeadCrm.FunctionalTests/LeadCrm.FunctionalTests.csproj -p:TestSuite=Regression
dotnet test src/LeadCrm.sln   # everything
```

The functional tests are integration tests. `Quick` runs the first two smoke tests, `Sanity` runs those plus core lead, agent, and image workflow tests, and `Regression` runs the full suite. Running the functional project without a flag defaults to `Regression`. GitHub Actions runs Quick on branch pushes, then runs Sanity and requests Copilot review for the PR. The suite uses isolated temporary storage and a fake Gemini HTTP response, so it does not call Gemini or require an API key. See [CRM-Test-Cases.md](./src/tests/LeadCrm.FunctionalTests/CRM-Test-Cases.md) for case coverage and UI-only cases that still require manual testing.

The unit tests exercise lead-readiness and document-review findings, and the prompt files and parser, directly, without hosting the web app, accessing storage, or calling Gemini.

## Change gate

For each change, start a new `feature/<change-slug>` branch from `main`, run unit and Quick functional tests before editing, add or update a functional test alongside behavior changes, and rerun the tests after editing. Pushing a feature branch runs unit + Quick checks, creates a PR, runs unit + Sanity checks, requests Copilot review, and queues auto-merge. The `main` branch requires a passing **CRM pipeline / verify** check and one approving review. If Copilot code review is unavailable for the account or organization, the workflow warns and waits for human approval. For fully automatic approval, enable Copilot code review and the repository settings **Allow Copilot to approve pull requests** and **Allow Copilot approvals to count toward merge requirements**.

## API

- `GET /api/leads?search=...&status=...`: list and filter leads
- `GET /api/leads/{id}`: retrieve one lead
- `POST /api/leads`: create a lead (`firstName`, `lastName`, and `email` are required); if the email already exists (case-insensitive), update that lead instead
- `PUT /api/leads/{id}/status`: change status to `New`, `Contacted`, `Qualified`, `Converted`, or `Lost`
- `POST /api/leads/{id}/documents`: submit a multipart `file` for a lead; PDFs with a full-name match are automatically marked `Verified`, while other accepted uploads start as `Pending`
- `GET /api/leads/{id}/documents/{documentId}/file`: download an uploaded document
- `PUT /api/leads/{id}/documents/{documentId}/review`: set `status` to `Pending`, `Verified`, or `Rejected`, with an optional review `note`
- `GET /api/agents`: list local agent tasks
- `POST /api/agents/run`: run an advisory task with `{ "leadId": "<guid>", "task": "lead-assessment" }`; tasks are `lead-assessment` and `document-review`
- PDF uploads automatically run the `pdf-validation` agent through the orchestrator before storage

New leads return `201 Created`. The form asks for confirmation before updating a lead with a matching email. Confirmed updates return `200 OK`; the lead's ID, status, and original creation date are preserved.

This is a local MVP. Add authentication, access controls, and a production database before exposing it to a network or using it for sensitive customer data.
The current app does not authenticate reviewers or scan uploads for malware. A full-name match is only a basic content check, not identity or authenticity verification.

## Agentic runtime

The app has an in-process orchestrator, advisory local agents, and an AI-assisted PDF upload workflow. The CRM screen does not expose agent controls. Agent workflows and PDF parsing limits are loaded from `AgentRuntime` in [appsettings.json](./src/LeadCrm.Api/appsettings.json). The advisory API uses `local-rules`; the PDF verification specialist sends the PDF and lead's full name to Google Gemini for OCR and comparison. PDF contents are not logged. `docs/rules.yaml` is a policy reference, not a dynamically loaded policy engine. These files describe the runtime and its guardrails:

- [docs/agent-architecture.md](./docs/agent-architecture.md): agent roles and orchestration boundaries
- [docs/rules.yaml](./docs/rules.yaml): machine-readable autonomy, approval, and data-handling rules
- [docs/SOP.md](./docs/SOP.md): operating procedures and failure handling
- [docs/skills.md](./docs/skills.md): CRM-specific agent skill definitions
- [docs/adrs/](./docs/adrs/): architecture decision records
