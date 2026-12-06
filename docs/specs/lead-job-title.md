---
id: SPEC-002
title: Add an optional Job title field to leads
status: Draft          # Draft → Approved → Implemented. Change to Approved after review.
owner: Rajdeep Singh
created: 2026-11-28
---

# Add an optional Job title field to leads

## Goal
Record a lead's job title (for example "Head of Procurement") so sales can see who they are talking to.

## Background
Leads currently have name, email, phone, company and source. Job title is the most common missing detail when qualifying a lead.

## Requirements
- **FR-001**: A lead has an optional `jobTitle` text field. Missing, empty or whitespace-only input is stored as `null`; any other value is trimmed.
- **FR-002**: `jobTitle` longer than 100 characters (after trimming) is rejected with HTTP 400 and the validation error `jobTitle: "Job title cannot exceed 100 characters."`. Nothing is saved.
- **FR-003**: `POST /api/leads` accepts `jobTitle`, and `GET /api/leads` and `GET /api/leads/{id}` return it.
- **FR-004**: When a lead is re-submitted with an existing email, `jobTitle` is replaced like the other optional fields, including being cleared when left blank.
- **FR-005**: The `search` filter on `GET /api/leads` also matches `jobTitle` (case-insensitive substring).
- **FR-006**: The "Add lead" form has a "Job title" input, and the leads table shows the job title under the lead's name when set.
- **FR-007**: Existing records in `App_Data/leads.json` without a `jobTitle` property keep loading, and return `jobTitle: null`.

## Out of scope
- Adding job title to the lead-readiness agent's optional-field count (see Open questions).
- A separate "edit lead" screen. Updating stays "re-submit with the same email".
- Migrating or rewriting existing `leads.json` data.

## Files to change

| Layer | File | Change |
|---|---|---|
| Core | `src/LeadCrm.Core/Models/Lead.cs` | Add `public string? JobTitle { get; set; }` after `Company` |
| Core | `src/LeadCrm.Core/Models/Requests.cs` | Add `public string? JobTitle { get; set; }` to `CreateLeadRequest` |
| Core | `src/LeadCrm.Core/Constants/` | Add `LeadLimits.MaxJobTitleLength = 100` (new file `LeadLimits.cs`) |
| Services | `src/LeadCrm.Services/Leads/LeadService.cs` | `CreateOrUpdateAsync`: validate length (FR-002), set `JobTitle = InputRules.CleanOptionalValue(request.JobTitle)`. `ListAsync`: add `JobTitle` to the search predicate (FR-005) |
| **Data** | `src/LeadCrm.Data/LeadStore.cs` → `UpsertAsync` (around line 75) | **Add `existingLead.JobTitle = lead.JobTitle;`**. Without this, updates by email silently drop the field (FR-004) |
| UI | `src/LeadCrm.Api/wwwroot/index.html` (form, around lines 119–122) | Add `<label for="jobTitle">Job title</label><input id="jobTitle" name="jobTitle" maxlength="100" autocomplete="organization-title">`. The submit code already sends every form field except `document`, so no script change is needed for sending |
| UI | `index.html` (table row, around line 216) | Under the name, show `escapeHtml(lead.jobTitle)` when set, using the existing `company` style |
| UI | `index.html` (search box, line 138) | Placeholder: "Search name, email, company or job title" |
| Tests | `src/tests/LeadCrm.FunctionalTests/CrmIntegrationTests.cs` | New tests listed under acceptance criteria |
| Docs | `README.md` → API section | Mention `jobTitle` as an optional field of `POST /api/leads` |

Agents, Prompts and Tools need **no** changes.

## Acceptance criteria
Each is a functional test unless noted.
- [ ] `CreateLeadStoresTrimmedJobTitle`: posting `jobTitle: "  Head of Sales  "` returns 201 and `"Head of Sales"`, and GET returns the same. (FR-001, FR-003) `[Trait("Category", "Sanity")]`
- [ ] `BlankJobTitleIsStoredAsNull`: posting `jobTitle: "   "` returns `jobTitle: null`. (FR-001)
- [ ] `JobTitleOverLimitIsRejected`: 101 characters returns 400 with a `jobTitle` error, and the lead does not exist. (FR-002)
- [ ] `JobTitleAtLimitIsAccepted`: exactly 100 characters returns 201. (FR-002)
- [ ] `DuplicateEmailUpdatesAndClearsJobTitle`: create with a title, re-submit the same email with a new title (200, new value), then re-submit with blank (200, `null`). (FR-004)
- [ ] `LeadSearchMatchesJobTitle`: searching for a unique job title returns exactly that lead. (FR-005)
- [ ] `LeadWithoutJobTitleInStoredJsonStillLoads`: seed a `leads.json` without the property, then GET returns the lead with `jobTitle: null`. (FR-007)
- [ ] Manual: the form shows the Job title input, and the table shows the title under the name. (FR-006)
- [ ] All existing unit tests and the full Regression functional suite still pass.

## Open questions
1. Should Job title count in the lead-readiness agent ("2 of 3 optional details recorded")? It's out of scope here because it changes that agent's output and its unit tests (they expect "of 3"). Answer yes or no before approving. A "yes" adds `Agents/Advisory/LeadReadinessAgent.cs` and `tests/LeadCrm.UnitTests/AgentUnitTests.cs` to the file list.

## Implementation notes
- Follow `AGENTS.md` and `.github/copilot-instructions.md`.
- Branch: `feature/lead-job-title`.
- Run unit and Quick tests before and after the change.
- Use the existing validation style in `LeadService` (a field → message dictionary). Don't throw exceptions for invalid input.
- Do not commit or push. Show the diff and test results.
