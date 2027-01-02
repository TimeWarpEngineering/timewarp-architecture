# Disposition — task 729-001

**Date:** 2027-01-02
**Outcome:** accepted-exceptions
**Rounds:** 3
**Final open count:** 0

## Summary

M1 through M7 are fixed. M8 is a new nit, recorded as `wontfix`.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M8 | nit | Two refusal paths still end at a platform page: a refused or merge-pending Microsoft 365 link, and a locked account on an open page. Both pages work and show no tenant data. Neither can happen until a tenant directory resolves slugs, which this task does not add. Fix them with the directory (729-002) or the tenant brand work (729-004). | reviewer-claude |

## Escalations

- None
