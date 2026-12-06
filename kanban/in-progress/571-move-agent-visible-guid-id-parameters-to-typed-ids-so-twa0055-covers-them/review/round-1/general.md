# Round 1 — general
**Date:** 2026-12-06
**Scope reviewed:** branch `task/571-move-agent-visible-guid-id-parameters-to-typed-ids` vs merge-base `b3e5a216d`, checked against the task and `## Goal (implementer restatement)`, plus the evidence screenshots.

## Summary

Agent-visible ids now travel as typed ids. `RenameCredential` and `RevokeCredential` take `CredentialId`. `OpenFeedback` and `GetFeedback` take `FeedbackItemId`. `UpdateRole` carries `RoleId` on the command. A new `web-ids` project holds `RoleId` and `FeedbackItemId`; `web-domain` and `web-contracts` both reference it and still do not reference each other. API routes use `{RoleId:RoleId}`, `{FeedbackItemId:FeedbackItemId}`, and `{CredentialId:CredentialId}`, and the emitted route constraint stays `guid`. The agent schema advertises a uuid string. List items expose the same typed id, so TWA0055 matches by simple type name. The recorded `## Results` cover build, the touched contract, handler, SPA, EF, and server tests, template-smoke for every matrix variant, lint-skills, and check-version. The restatement matches the task and the 2026-12-06 shared-ids decision. No product defect in the diff or on the viewed pages.

## Issues

None.
