# Round 1 — general
**Date:** 2026-12-16
**Scope reviewed:** branch `task/622-generated-apps-get-their-own-user-secrets-id` vs merge-base `3d986c599`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

`template.json` lists the template's two `UserSecretsId` GUIDs under `guids`, so `dotnet new` replaces each one per generation. The web-server id in `AiChatDefaults` and `AiPreflight` follows that replacement. Template smoke fails when a generated id is the template's, when a template id literal remains, when a template csproj id is missing from `guids`, or when two generations share an id. The recorded smoke trees match that claim: SmokeDefault's web-server, `AiChatDefaults.UserSecretsId`, and `AiPreflight.UserSecretsId` are `2d7c9737-c000-468d-96fd-4ca6367c7241`, the AppHost id is different, Contoso.Shop has another pair, and neither tree still contains `0e53fdd3` or `a3d4de92`. The goal restatement matches the task. One Design sentence names the package readme as if generation rewrote it.

## Issues

### Issue 1 — Severity: nit
- File: tools/dev-cli/services/template-smoke/template-smoke-user-secrets-ids.cs:8
- Description: Opportunity. The Design region says generation replaces the readme's `--id` lines so they follow the csproj. Trigger: a generated app from this template. Impact: root `readme.md` is the NuGet package readme (`timewarp-architecture-template.csproj` packs it at `PackagePath=\`) and is not template content. `artifacts/template-smoke/work/SmokeDefault` and `Contoso.Shop` have no `readme.md`. Those `--id` lines stay the template id, which the readme itself says. The Design sentence says they follow the csproj.
- Suggestion: Delete "and the readme's --id lines" from that sentence. Recurrence: the pack allow-list already keeps the readme out of the template content; no new check.
- Status: wontfix
