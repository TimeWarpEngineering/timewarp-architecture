# Round 2 — merged findings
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
- Disposition notes: Fixed in `7ff7aeeb7`. The `--api` row now points at the paths web-server does not own. The `--yarp` row names the `WebServerApiRoutePrefixes` prefixes, `/api`, `/api/health`, the remaining `/api/*` catch-all to `api`, `/grpc/*` to `grpc`, and other paths to `web-server`, and it limits the Container Apps edge to yarp off and web on. Checked against `ingress-resource.cs` lines 361–386, `program.cs` lines 92–97, `IngressPaths`, and the golden prefix list. The documents test requires those sentences and rejects `routes `/api/*` to`. Recorded fix-pass gates (build, the documents tests, lint-skills, audit) cover this delta and were not re-run.

## Duplicates / conflicts

- One reviewer. No new findings. M1 is the only carried id.

## Evidence

No screenshots were listed for this review. None were viewed.
