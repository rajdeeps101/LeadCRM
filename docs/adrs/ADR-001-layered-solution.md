# ADR-001: Layered multi-project solution

**Status:** Accepted, 2026-11-27

## Context
LeadCrm started as one web project: `Program.cs` held routing, validation and workflow logic, and the Gemini prompt was a C# string inside the agent. Our team's enterprise repo (`ClientManagement.Enterprise.AIAgent`) splits the same concerns into separate projects, and we want LeadCrm to read the same way.

## Decision
Split the code into `src/` projects: Api (host), Core (shared types), Services (workflows), Agents (orchestrator and agents), Prompts (prompt files), Tools (external APIs) and Data (storage), with tests under `src/tests/`. Dependencies point one way: Api → Services → Agents → Prompts/Tools, and everything may use Core.

The UI stays in `LeadCrm.Api/wwwroot/` because it is a single static HTML file with no build step. If it becomes a React/Vite app, it moves to its own `LeadCrm.Web` project.

## Consequences
- Each change has an obvious home, and agents can't reach storage by accident.
- More projects to build. That's acceptable at this size.
- HTTP behaviour, error messages and stored data formats are unchanged; the functional suite is the guard.
