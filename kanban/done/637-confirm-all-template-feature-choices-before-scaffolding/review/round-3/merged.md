# Round 3 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: skills/tw-architecture-start/SKILL.md:86
- Description: Violation. The flag table told the person that YARP sends every `/api/*` path to the api container, and that everything else goes to web-server. `ingress-resource.cs` sends web-hosted `/api/<segment>/*`, `/api`, and `/api/health` to web-server, and only the remaining `/api/{**catch-all}` to api. The published web-server is the Container Apps edge only when yarp is off and web is on.
- Suggestion: Rewrite the api dependency and the yarp Includes cell from the ingress routes, and lock that wording in `Skill_Given_.Text_Should_StateTheBootstrapFlow`.
- Source: general
- Disposition notes: Fixed in `7ff7aeeb7`. Round 2 confirmed the wording against `ingress-resource.cs` and `program.cs`. Round 3 did not reopen it. The round 3 delta does not touch the skill table.

## Duplicates / conflicts

- One reviewer. No new findings. M1 is the only carried id.

## Evidence

No screenshots were listed for this review. None were viewed.
