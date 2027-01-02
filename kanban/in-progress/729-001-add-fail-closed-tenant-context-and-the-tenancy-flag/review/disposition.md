# Disposition — task 729-001

**Date:** 2027-01-02
**Outcome:** accepted-exceptions
**Rounds:** 4
**Final open count:** 0

## Summary

M1 through M7 are fixed. M8 (round 3) and M9 (round 4) are nits, recorded as `wontfix`.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M8 | nit | Two refusal paths still end at a platform page: a refused or merge-pending Microsoft 365 link, and a locked account on an open page. Both pages work and show no tenant data. Neither can happen until a tenant directory resolves slugs, which this task does not add. Fix them with the directory (729-002) or the tenant brand work (729-004). | reviewer-claude |
| M9 | nit | `skills/tw-architecture-start/SKILL.md` lists five flags and says every flag defaults to true. It does not mention `tenancy`, which defaults to false. The command it gives still generates a correct single-tenant app, and a tenancy-on app cannot resolve an organization until 729-002. Add the flag to that skill and its eval in 729-002. | reviewer-claude |

## Escalations

- None
