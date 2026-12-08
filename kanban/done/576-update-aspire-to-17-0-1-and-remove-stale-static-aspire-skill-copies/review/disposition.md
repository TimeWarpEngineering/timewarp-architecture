# Disposition — task 576

**Date:** 2026-12-08
**Outcome:** accepted-exceptions
**Rounds:** 1
**Final open count:** 0

## Summary

One general reviewer at effort 3 read the branch diff against `master`. The product change is the
two pins in `Directory.Packages.props`, one Design sentence in `postgres-resources.cs`, and three
comment edits in `publish-target.cs`, plus the deletion of exactly the 14 vendored Aspire skill
directories. The keep decisions were re-verified against the restored packages: the EF preview's
code is unchanged from the previous build, `EnvironmentCallbackAnnotation` is unchanged in
Aspire.Hosting 17.0.1, and the container registry API is still experimental. No bug was found. One
suggestion about the local test record is closed as wontfix because the required CI check covers it.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M1 | suggestion | `api-server-integration-tests` and `web-spa-integration-tests` were left to CI. The required `ci (integration)` leg runs the whole integration group on this pull request, and the walk merges only when it is green. The record states the deferral. | review oracle |

## Escalations

- None.
