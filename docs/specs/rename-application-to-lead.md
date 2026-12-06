---
id: SPEC-004
title: Rename the application to Lead CRM application
status: Draft
owner: Rajdeep Singh
created: 2026-12-06
---

# Rename the application to Lead CRM application

## Goal
Use **Lead CRM application** as the user-facing name instead of **CRM application**.

## Background
The desired product name includes “Lead” to identify the app as the lead-management CRM.

## Requirements
- **FR-001**: User-facing application branding uses the exact name “Lead CRM application.”
- **FR-002**: Replace user-facing references that identify the product as “CRM application,” including the browser title and main page heading.
- **FR-003**: Preserve “lead” terminology when it refers to the app’s lead-management domain, such as lead records, forms, and API routes.
- **FR-004**: The rename does not change application behavior, APIs, stored data, or technical identifiers.

## Out of scope
- Renaming the GitHub repository, .NET projects, assemblies, namespaces, or API routes.
- Replacing domain terms such as “lead” or “lead management” when they do not refer to the product name.

## Files to change
| Layer | File | Change |
|---|---|---|
| UI | `wwwroot/index.html` | Update the browser title and visible product branding. |
| Docs | `README.md` | Update the product name where it identifies the application. |
| Tests | `FunctionalTestCases/CrmIntegrationTests.cs` | Add or update a check for the user-facing application name if the home page is covered there. |

## Acceptance criteria
- [ ] The browser title and main page heading identify the product as “Lead CRM application.”
- [ ] Product branding uses “Lead CRM application” instead of “CRM application.”
- [ ] Lead-management terminology and application behavior remain unchanged.
- [ ] Unit tests and the Quick functional suite pass.

## Open questions
None.

## Implementation notes
- Follow `AGENTS.md` and `.github/copilot-instructions.md`.
- Treat this as a user-facing name change only; do not rename technical identifiers.
