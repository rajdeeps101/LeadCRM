# ADR-003: JSON file storage for the local MVP

**Status:** Accepted (records the existing design)

## Context
LeadCrm is a local MVP and shouldn't need a database server.

## Decision
`LeadStore` keeps all leads in `App_Data/leads.json` and uploaded files in `App_Data/documents/<leadId>/`. One `SemaphoreSlim` serialises access; writes go to a temp file that then replaces the original.

## Consequences
- Zero setup, and data survives restarts.
- Unsuitable for concurrent multi-instance hosting or large volumes. Replace it with a real database (behind the same `LeadStore` operations) before production use.
