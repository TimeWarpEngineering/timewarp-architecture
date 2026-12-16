# Round 1 — merged findings
**Date:** 2026-12-16
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: nit — Status: wontfix
- File: tools/dev-cli/services/template-smoke/template-smoke-user-secrets-ids.cs:8
- Description: Opportunity. The Design region says generation replaces the readme's `--id` lines so they follow the csproj. Trigger: a generated app from this template. Impact: root `readme.md` is the NuGet package readme (`timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj` packs it at `PackagePath=\`) and is not template content. The smoke trees under `artifacts/template-smoke/work/SmokeDefault` and `Contoso.Shop` have no `readme.md`, and neither tree still contains `0e53fdd3` or `a3d4de92`. The package readme keeps the template id and says so. The Design sentence says the opposite.
- Suggestion: Delete "and the readme's --id lines" from that sentence. Recurrence: the pack allow-list already keeps the readme out of template content.
- Source: general
- Disposition notes: wontfix. The generated ids, the constants, and the upgrade notes are right. A one-clause Design slip does not hold the walk. Decided by the review oracle (2026-12-16).

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

No screenshots were listed for this review. None were viewed.

The generation claim was checked by reading the existing smoke trees (not a new build, test, or audit). `rg --no-ignore` over `artifacts/template-smoke/work` found no `0e53fdd3` or `a3d4de92` outside `bin` and `obj` (none there either). SmokeDefault web-server, `AiChatDefaults.UserSecretsId`, and `AiPreflight.UserSecretsId` are `2d7c9737-c000-468d-96fd-4ca6367c7241`; its AppHost id is `65e0ed21-9514-43a2-b335-2d556360d5ce`. Contoso.Shop web-server and both constants are `2464a9f6-b5f9-4f48-96d2-aab54eb18ef9`; its AppHost id is `e2a3f95a-0834-4cc2-83e4-8efdc3b3948f`. That matches the recorded `## Results`.
