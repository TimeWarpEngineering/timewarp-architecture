# Round 4 — general
**Date:** 2026-12-18
**Scope reviewed:** fix delta `9f6f03305..HEAD` (CI red on two tests: `e24f55fe5` and the kitchen land `78fd914b2`), `task.md`, `work.md` `## Goal (implementer restatement)` and the fix-pass-4 record, and the three evidence screenshots. Prior round files were not edited.

Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

Fix pass 4 updates two tests that went red after delegation, and records why. The onboarding prompt test now requires a command member's wire name when the sample sets it. `ActForPrincipalId` is optional (`complete-agent-token-issuance-contracts.cs:96-97`). The link recipe leaves it unset, `ContractSerializationDefaults` writes null properties, and the old loop then demanded that name in the paste script. The issuance `[Operation]` details still tell the agent to send the field. Members the sample sets (`KeyId`, `Challenge`, `Signature`, `Scopes`, and the other commands' set members) are still required in the recipe.

The cookie-only OpenAPI example moved from `GET /api/admin/roles` to `POST /api/agent-links/{agentHumanLinkId}/approve`. `GetRoles` is `SessionOrAgentToken` (`get-roles-contracts.cs:32-36`), so that operation lists two requirements. Approve stays on the human session and the mock session (`approve-agent-human-link-contracts.cs:14-18`). `OpenApiOperationSecurity` publishes one `IdentitySessionCookie` requirement for that pair and the sentence that an agent bearer is not accepted (`open-api-operation-security-server.cs:175-182`). The test still asserts one scheme and that sentence. `Dual_Route_Should_List_Session_And_Bearer_As_Alternatives` still covers a two-scheme route. Both edits state the change in the file's Design region and in `work.md`.

The fix-pass-4 record covers `./bin/dev build`, `agent-link-onboarding-prompt-tests.cs`, `open-api-operation-security-tests.cs`, and `ganda repo audit --fix`. No gate was re-run. The restatement still matches requirements 1–9. The screenshots are the same pages as earlier rounds. No new issues.

## Issues

<!-- None. M1, M2, and M3 stay fixed. Do not invent findings. -->
