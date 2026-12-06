---
id: SPEC-XXX
title: <Short name of the change>
status: Draft          # Draft → Approved → Implemented
owner: <Your name>
created: <YYYY-MM-DD>
---

# <Short name of the change>

## Goal
<One or two sentences: what the user gets.>

## Background
<Why we need it. What happens today.>

## Requirements
- **FR-001**: <One testable behaviour.>
- **FR-002**: <…>

## Out of scope
- <What the agent must NOT change.>

## Files to change
| Layer | File | Change |
|---|---|---|
| <Core/Services/Data/Agents/Prompts/Tools/Api/Tests/Docs> | `<path>` | <what changes> |

## Acceptance criteria
- [ ] <Test name or manual check> (FR-001)
- [ ] All existing unit tests and the full Regression functional suite still pass.

## Open questions
1. <Decisions you still need to make. Resolve them before setting status to Approved.>

## Implementation notes
- Follow `AGENTS.md` and `.github/copilot-instructions.md`.
- Branch: `feature/<slug>`.
- Do not commit or push. Show the diff and test results.
