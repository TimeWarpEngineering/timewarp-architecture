# Round 2 — general
**Date:** 2026-12-09
**Scope reviewed:** fix delta since round 1: `0bfea5778..c449e1850` (commit c57a5bc35, the round-1 fix pass, and c449e1850, a kanban land). Product files: `agent-site-search-application.cs`, `agent-site-search-catalog-server.cs`, `agent-discovery-endpoints-server.cs`, `markdown-content-negotiation-server.cs`, `agent-site-search-tests.cs`, `llms.txt`, `agent-readiness-tests.cs`.

## Summary

The fix pass addresses round-1 M1, M2, M3, and M5. `IsPublicOperation` now compares `PermissionIds.Prefix(policy)` to the prefixes of `PermissionIds.AdminAccess` and `PermissionIds.DeveloperAccess`. This matches the old `StartsWith("admin.")` behavior for every current id: `Prefix("admin.access")` is `admin`. A bare `admin` policy is now excluded too, which is stricter. The new `IsNullOrWhiteSpace` skip keeps `Prefix` from throwing on a blank policy. `IsPublicPage` takes a bool. The server-side corpus compares the page policy to `AuthorizationConstants.Policies.Anonymous`, which lives in web-spa (`features/authorization/authorization-constants.cs`), so the Design-region reason holds. The Design regions and the Poppy row in `llms.txt` now describe what the code does. The new agent-readiness cases are real coverage. `agent-chat` and `grouped by section` do not occur in `llms.txt`, `auth.md`, `index.md`, or `.well-known/` (checked with `rg`), so those hits can only come from the operation index and the page index. `grouped by section` is the `SiteMapPage` `[Page]` Description. No assertion was loosened, and the unit cases were changed only to fit the new `IsPublicPage(bool, …)` signature, plus three new `PermissionIds`-based operation cases. No new defects were found.

## Issues

None.

## Recorded gates

`## Results` records the fix-pass gates: `./bin/dev build` passed (0 warnings, 0 errors), the unit runfile passed (6 tests), and the agent-readiness class passed (21 tests). These cover every product file the delta changes. The Design-region and `llms.txt` edits are prose only. The reviewer ran no build, test, audit, or hook. The only commands run were read-only `rg` and `git show`.
