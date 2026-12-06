# ADR-002: Prompts as embedded Markdown files

**Status:** Accepted, 2026-11-27

## Context
Prompt text written as C# string concatenation is hard to read and review, and mixes prompt wording with transport code.

## Decision
Every prompt is a `.md` file in `LeadCrm.Prompts` with a frontmatter block (`name`, `version`, `description`, `placeholders`). The files are embedded resources, parsed by `MarkdownPromptParser`, exposed through `AgentPrompts` and assembled by factories. Soft-wrapped lines are joined with a space, so the rendered text matches the original string exactly. A unit test pins this.

## Consequences
- Prompt changes show up as readable diffs in `.md` files.
- Placeholders are explicit, and a missing value fails loudly.
- Prompts can't be edited without a rebuild. That's intended: prompt changes go through review and tests like code.
