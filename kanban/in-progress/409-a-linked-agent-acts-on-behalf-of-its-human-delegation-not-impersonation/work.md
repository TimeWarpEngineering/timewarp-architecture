# Work — task 409

## Goal (implementer restatement)

A human (H) can let a linked agent (A) call the app's API for them. A never signs in as H and
never holds H's credentials: every request is A's own bearer token, which may name H as the
subject. Authorization uses H's rights limited by what H granted; audit records A as the actor
and H as the subject.

Acceptance:

1. The approved link stores a grant: nothing, "everything I can do", or a chosen set of H's
   permissions, plus an optional expiry. H sets it when approving or later, can change or clear
   it, and revoking the link ends it at once.
2. Credential management (`credential.manage.self`) and link management
   (`agent-link.manage.self`, which covers approve/deny/grant) are never delegable, whatever the
   grant says. A delegated token cannot request or approve links, so there are no chains.
3. At token issuance A may name H (`ActForPrincipalId`). Without an approved link that carries an
   unexpired grant the request is 403 `unapproved_delegation` and no token is issued. The token
   carries the subject and the link id beside the actor, and cannot outlive the grant expiry.
4. On every delegated request the effective rights are H's current permissions ∩ the grant −
   never-delegable. A lost right, a changed or cleared grant, an expiry, or a revoked link takes
   effect on the next request.
5. Caller resolution exposes subject and actor separately (`ICurrentPrincipalAccessor`,
   `AgentCaller`). "Whose data" reads the subject; "who did it" reads the actor. A delegated
   bearer plus a different principal's cookie resolves to no caller (fails closed).
6. Human-feature contracts H can call are reachable by a delegated agent; the route decision is
   recorded.
7. Changes made under delegation record actor and subject, and the app shows it where it
   already shows who changed something.
8. The agent-links page shows each linked agent's grant, expiry, and last use, and lets H change
   or revoke it.
9. No per-resource grants, per-action approvals, or step-up prompts.

Tests: allowed, beyond the grant, never-delegable, after H loses a right, after expiry, after
revoke, no link, a delegated bearer plus another principal's cookie.

## Results

A linked agent can now act for its human through delegation, not impersonation. On an approved
link the human sets a grant: everything they can do, or chosen permissions, with an optional
expiry. They set it on approve or later from the Agent links page, where they can also change,
clear, or revoke it. At token issuance the agent may name the human (`ActForPrincipalId`). It gets
a token only for an approved link that carries an unexpired grant (otherwise 403
`unapproved_delegation`). That token holds the human as subject and the link id beside the agent
(the actor), and it lives no longer than the grant. On every delegated request, web-server checks
the live link and computes the human's current permissions ∩ the grant − never-delegable
(`credential.manage.self`, `agent-link.manage.self`). A lost right, a changed or cleared grant, an
expiry, or a revoke therefore takes effect on the next call. `ICurrentPrincipalAccessor` and
`AgentCaller` now carry subject and actor separately (`CurrentCaller`). A bearer and a cookie that
name different people do not resolve to a caller: the request fails closed. Every contract whose
policy is a delegable permission accepts `SessionOrAgentToken`: profile (including avatar and the
anonymous `GetProfile`, which reads a delegated bearer), settings, admin roles and principals,
feedback filing, attachments, and admin reply. Handlers that check a permission in code (attachment
download, owner names, principal profile fields) ask one `CallerPermissionCheck`, so the grant
holds there too. Credential, passkey, and link management, and the in-app assistant's contracts,
stay off the delegated path.
Feedback records which agent filed or replied (`FiledByAgentPrincipalId`,
`ActingAgentPrincipalId`), and both feedback item pages show it. Every delegated request is tagged
on the activity and logged. The migration is `AddAgentLinkDelegationGrant`.

### How to validate

Smoke: sign in, open `/AgentLinks` with an approved link, choose Change grant, tick one
permission, pick 7 days, and Save grant. Expect: the row shows that permission under Can act for
you, an expiry date, and Last acted for you: Never. Then, as the agent, run
`complete-agent-token-issuance` with `actForPrincipalId` set to your account id. Use the token to
POST `api/feedback`. Expect: 200. `/Feedback/{id}` shows "(by a linked agent)", and
`/Admin/Feedback/{id}` shows "Filed by: Linked agent <id> for the owner". After Revoke, the same
token gets 401.

Smoke (fix pass 1): with a grant of `profile.write` only, the delegated token gets 403 on
`GET api/users/current/profile` and a 404 on `GET api/feedback/attachments/{id}` for your own
attachment. Change the grant to `profile.read` and `feedback.file.self`. Expect: the profile GET
returns your display name (not the demo "alias"), and your attachment downloads.

Gates (this tree):

- `./bin/dev build`: PASS, 0 errors and 0 warnings (438.1s, final tree).
- `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs`: PASS, 11/11
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-delegation-tests.cs`: PASS, 9/9. Re-run after the beyond-the-grant case moved from SubmitFeedback to UpdateProfile under a `profile.read` grant.
- `./bin/dev test source/container-apps/web/features/feedback/feedback-triage-tests.cs`: PASS. The FilerReply scheme assertion changed to `SessionOrAgentToken`.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/profile/update-profile-session-tests.cs`: PASS. Anonymous now gets 401 with a Bearer challenge, because the endpoint also accepts the agent scheme.
- `./bin/dev test source/container-apps/web/platform/authorization/permission-evaluator-tests.cs`: PASS, 13/13. It covers the shared include `permission-evaluator-fakes-tests.cs`, which now has a file-scoped namespace (IDE0161).
- `./bin/dev test source/container-apps/web/platform/authorization/permission-evaluator-agent-tests.cs`: PASS, 6/6 (same include)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/agent-link-grant-playwright-tests.cs`: PASS, 1/1. This is the evidence capture.
- Covering runfiles for changed production code: PASS for agent-human-link-tests, list-agent-human-links-tests, revoke-agent-human-link-tests, feedback-filing-tests, feedback-admin-tests, identity-progressive-profile-gate-tests, invoke-metered-capability-tests, update-profile-tests, credit-pack-checkout-tests, and web-spa AgentLinksPageRevoke_.
- `./bin/dev test --project web-server-integration-tests` (run once, mid-change): 760 passed and 1 failed. The failure was update-profile-session-tests, which was fixed and re-run above.
- `ganda repo audit --fix`: PASS, 47/47. Its fix set the executable bit on the new runfile. The first run failed `analyzer-suppressions` on a `NoWarn` copied into the new runfile. The fix removed the copy and corrected the diagnostics: `var` for IDE0007, and a file-scoped namespace in the shared fakes file.
- `./bin/dev template-smoke --matrix`: SmokeDefault, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc, and SmokeWebOnly were OK. SmokeNoPostgres FAILED, because the two new test files referenced the feedback slice and `PostgresWebHost`, and that variant ships neither. The fix rewrote the beyond-the-grant integration case without feedback and added the Playwright evidence test to the `!postgres` exclude in `.template.config/template.json`. Then `./bin/dev template-smoke --variant SmokeNoPostgres` passed: SmokeNoPostgres OK, template smoke SUCCEEDED.

Gates, fix pass 1 (review round 1, M1 and M2):

- `./bin/dev build`: PASS, 0 errors and 0 warnings (117.3s, final tree). The first build of the pass failed TW0007 and TWA0023 in the new shared fakes; fixed by naming the include in `.editorconfig` `TW0007.excluded_files` (the rule the config's own comment gives for `#:include` files, like `permission-evaluator-fakes-tests.cs`) and type-stem singleton names.
- `./bin/dev test source/container-apps/web/features/agent-links/agent-link-delegation-tests.cs`: PASS (adds `AgentLinkDelegationReach_Given_`, the M2 recurrence check).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-delegation-tests.cs`: PASS (adds GetProfile inside and outside a `profile.read` grant, and GetSiteSettings inside and outside a `settings.read` grant).
- `./bin/dev test source/container-apps/web/features/profile/get-profile/get-profile-tests.cs`: PASS (adds delegated with and without `profile.read`).
- `./bin/dev test source/container-apps/web/features/profile/profile-avatar-tests.cs`: PASS. First run failed IDE0021 in the new shared fakes (this runfile has no NoWarn); fixed with block-body constructors and re-run.
- `./bin/dev test source/container-apps/web/features/feedback/feedback-attachment-tests.cs`: PASS (adds `Download_Should_HoldALinkedAgentToItsHumansGrant`, the M1 recurrence check at the handler; in-memory integration hosts have no feedback storage, so there is no HTTP case).
- `./bin/dev test source/container-apps/web/features/feedback/feedback-attachment-submit-tests.cs`: PASS
- `./bin/dev test source/container-apps/web/features/feedback/feedback-admin-tests.cs`: PASS
- `./bin/dev test source/container-apps/web/features/feedback/feedback-owner-name-tests.cs`: PASS
- `./bin/dev test source/container-apps/web/features/feedback/feedback-triage-tests.cs`: PASS (ReplyToFeedback scheme assertion is now `SessionOrAgentToken`).
- `./bin/dev test source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs`: PASS
- `./bin/dev test source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs`: PASS
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/feedback-postgres-persistence-tests.cs`: PASS
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/admin/roles/roles-authorization-tests.cs`: PASS after one fix (an ordinary agent bearer is now 403, not 401).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/admin/principals/principals-authorization-list-set-roles-tests.cs`: PASS (agent bearer 403).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-agent-tests.cs`: PASS (reply with an ordinary agent token is 403).
- Covering tests for switched contracts and changed accessors: PASS for principals-authorization-get-principal-tests, role-resolution-failure-tests, set-role-permissions-lockout-tests, create-role-endpoint-tests, admin-feedback-authorization-human-tests, site-settings-endpoint-tests, profile-avatar-endpoint-tests, get-profile-session-tests, update-profile-session-tests, web-spa assistant-identity-tests, permission-evaluator-tests, permission-evaluator-agent-tests.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings. It changed nothing.

Gates, fix pass 3 (review round 2, M3; Design-region comments only):

- `./bin/dev build`: PASS, 0 errors and 0 warnings (371.3s).
- `./bin/dev test source/container-apps/web/features/profile/profile-avatar-tests.cs`: PASS (covers `DeleteProfileAvatar`).
- `./bin/dev test source/container-apps/web/features/feedback/feedback-triage-tests.cs`: PASS (covers `ReplyToFeedback` and `AddFeedbackNote`).
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings. It changed nothing.

Gates, fix pass 4 (CI red: `ci (integration)` run 50115739406, two stale tests; test files only):

- Cause 1: `AgentLinkOnboardingPrompt_.Build_Should` serialized every `CompleteAgentTokenIssuance.Command` member and required each name in the onboarding recipe, so the new optional `ActForPrincipalId` (null, not sent by the recipe) failed it. The check now skips members the sample leaves null; the Design region records why.
- Cause 2: `OpenApiOperationSecurity_.Cookie_Only_Route_Should_Require_The_Session` used `GET /api/admin/roles` as its cookie-only example. Admin roles take the agent bearer since fix pass 1 (M2), so it lists two requirements. The example is now `POST /api/agent-links/{agentHumanLinkId}/approve`, which stays session-only because `agent-link.manage.self` is never delegable.
- `./bin/dev build`: PASS, 0 errors and 0 warnings (203.9s).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-link-onboarding-prompt-tests.cs`: PASS
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-operation-security-tests.cs`: PASS
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings. It changed nothing.

Evidence (`evidence/readme.md`). The shots come from the in-process Playwright host, because
`dev run` could not bind ports that another session's AppHost held:

- [evidence/agent-links.png](evidence/agent-links.png): `/AgentLinks`, showing the grant, expiry, and last use of an approved link.
- [evidence/agent-links-grant-editor.png](evidence/agent-links-grant-editor.png): `/AgentLinks`, with the grant editor open.
- [evidence/feedback-item.png](evidence/feedback-item.png): `/Feedback/{id}`, showing the filer's reply marked "(by a linked agent)".
- [evidence/admin-feedback-item.png](evidence/admin-feedback-item.png): `/Admin/Feedback/{id}`, with the Filed by row and the agent shown in Activity.

Review round 1 (general, effort 3, 2026-12-17). Fix pass 1 addresses both findings (no UI
change, so no new evidence):

- M1 fixed. `DownloadFeedbackAttachment` reads the caller (subject and actor). A delegated caller
  needs `feedback.file.self` in its effective rights for the human's own file, and
  `admin.feedback.read` or `feedback.read` for anyone else's. The new
  `CallerPermissionCheck` (platform/authorization) is the one place that picks the evaluation:
  delegated → `DelegatedPermissionEvaluator`, ordinary agent → its scopes, human → its roles.
  `FeedbackOwnerNames`, `GetPrincipal`, and `ListPrincipals` use it too, since they had the same
  human-session fallback for `admin.profiles.read`.
- M2 fixed. Settings, admin roles and principals, avatar (contracts and hand-written endpoints),
  attachment upload and remove, and admin reply now use `SessionOrAgentToken`. `GetProfile`
  stays anonymous; `HttpCurrentPrincipalAccessor` authenticates a delegated bearer on an
  anonymous route that has no other identity, and the handler requires `profile.read` (403
  otherwise). An ordinary agent token on those routes is now 403 instead of 401.

- M1: a delegated token can download feedback attachments outside the grant (`download-feedback-attachment-handler-application.cs`).
- M2: the grant offers human-feature permissions whose contracts are still session-only or, for profile read, anonymous.
- Counts: bug 2 open, suggestion 0, nit 0.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

Review round 2 (general, effort 3, 2026-12-18). Scope was the fix delta, not the whole branch. No gate was re-run. The fix-pass record covers the build, the M1 and M2 tests, and audit.

- M1 fixed. Delegated attachment download is held to the grant in `CallerPermissionCheck`.
- M2 fixed. Delegable human-feature contracts, including the hand-written avatar and attachment endpoints, accept `SessionOrAgentToken`. `GetProfile` reads a delegated bearer and requires `profile.read`.
- M3 open (nit). `delete-profile-avatar-contracts.cs` Design still says there is no agent-token scheme. `add-feedback-note-contracts.cs` still says `ReplyToFeedback` stays on the human schemes.
- Counts: bug 0 open / 2 fixed, suggestion 0, nit 1 open.
- Disposition: pending a fix pass for M3. Not clean.
- Paths: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`.

Fix pass 3 (M3): the Design region of `delete-profile-avatar-contracts.cs` now records the route
decision (human sessions and the agent token, policy `profile.write` unchanged), and
`add-feedback-note-contracts.cs` says `ReplyToFeedback` takes human sessions and the agent token
since task 409. No attribute or behavior change. The other "No agent-token scheme" Design lines
are in the in-app assistant (`agent-chat`) contracts, which the task leaves off the delegated path.

Review round 3 (general, effort 1, 2026-12-18). Scope was the Design-region delta
`3213f44d9..e0e87c28e`, not the whole branch. No gate was re-run. The fix-pass-3 record covers
the build, `profile-avatar-tests`, `feedback-triage-tests`, and audit.

- M1 fixed (carried). Delegated attachment download stays on `CallerPermissionCheck`.
- M2 fixed (carried). Delegable human-feature contracts accept `SessionOrAgentToken`.
- M3 fixed. Avatar-delete Design records `SessionOrAgentToken` and `profile.write`. The note
  contract's Design records that `ReplyToFeedback` takes human sessions and the agent token
  under `admin.feedback.manage`. Both match the attributes.
- Counts: bug 0 open / 2 fixed, suggestion 0, nit 0 open / 1 fixed.
- Disposition: clean. No wontfix. No escalation.
- Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.

Review round 4 (general, effort 1, 2026-12-18). Scope was the CI fix delta `9f6f03305..HEAD`, not the whole branch. No gate was re-run. The fix-pass-4 record covers the build, `agent-link-onboarding-prompt-tests.cs`, `open-api-operation-security-tests.cs`, and audit.

- M1 fixed (carried). Not in this delta.
- M2 fixed (carried). Not in this delta.
- M3 fixed (carried). Not in this delta.
- The onboarding prompt requires wire names for members the sample sets. Optional `ActForPrincipalId` stays out of the link recipe; the issuance operation details still name it.
- The cookie-only OpenAPI example is `POST /api/agent-links/{agentHumanLinkId}/approve`, which stays on the human session. `GET /api/admin/roles` is `SessionOrAgentToken` and lists two requirements.
- Counts: bug 0 open / 2 fixed, suggestion 0, nit 0 open / 1 fixed.
- Disposition: clean. No wontfix. No escalation.
- Paths: `review/review-framework.md`, `review/round-4/general.md`, `review/round-4/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2
- Fix pass 1: M1 and M2 fixed (see Results). Round 2 pending.
- Round 2: Blocked — open M3
- Fix pass 3: M3 fixed (Design regions only). Round 3 pending.
- Round 3: Done
- Round 4: Done
## Notes

- **Route decision (requirement 6).** Human-feature contracts accept
  `AuthenticationSchemeNames.SessionOrAgentToken` (session, mock session, and agent token). This
  is safe for agents that are not delegated: their scopes map to no `profile.*` or
  `feedback.file.self` permission, so the policy still refuses them. The constant's Design region
  records this.
- **api-server refuses delegated tokens** (401). It has no agent-links store, so it cannot check
  the live link on each request. Human features live on web-server, so this blocks no flow
  today.
- `GetProfile` is anonymous and dual-mode. On that route only, `HttpCurrentPrincipalAccessor`
  authenticates the agent-token scheme when no cookie identity exists and an Authorization header
  is present, and accepts only a delegated caller. An ordinary agent token, or a failed or revoked
  one, still gets the demo profile there (public demo data), as before.
- Admin routes accept the agent scheme. A linked agent acting for an administrator with
  "everything I can do" can therefore manage roles, principals, and agent scopes, which is what
  the administrator could do. Ordinary agent tokens cannot: no agent scope expands to `admin.*`.
- The in-app assistant's `AgentChats` contracts (chat target, models) stay session-only. The task
  puts the assistant out of scope, and the reach check skips that namespace by name.
- Loss of a right and expiry are proved without a host (`agent-link-delegation-tests.cs` with a
  manual clock and a real role store). Revoke, cleared grant, beyond-the-grant, never-delegable,
  no link, and cookie mix are proved over HTTP. In-memory integration hosts have no feedback
  storage, so the feedback audit path is proved by the Playwright evidence test and the domain
  and contract map.
- Last use is stamped at most once every 5 minutes per link (`AgentLinkDelegationSource.UseStampInterval`).

## Checklist additions

- None.

## Refactor proposal

- Move the agent-token handler's delegation re-check into one shared platform service. api-server
  could then accept delegated tokens once it can read links, for example through a link lookup
  contract.

## Spec corrections

- None.

## Learnings

- Goal restatement vs task: no misread. The nine acceptance points match requirements 1–9. Issuance uses a distinct 403 `unapproved_delegation` instead of the `unapproved_scope` title. That is the same refusal the task describes (no token). It is not a misread.
- Round 2 re-read the restatement against the task. Still no misread.
- Round 3 re-read the restatement against the task. Still no misread. The nine acceptance points still match requirements 1–9.
- Round 4 re-read the restatement against the task. Still no misread. The nine acceptance points still match requirements 1–9. Issuance still uses `unapproved_delegation` for the refusal the task describes.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 203596e1-a6aa-4a36-81d6-718022f39276, max-turns 500, Done — 2026-12-17T16:27:56Z
- Review oracle: general, effort 3, grok, print mode, 2026-12-17. Round 1 left M1 and M2 open. Disposition pending a fix pass.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a284d5-c97b-76f1-904f-477b8b19321d, max-turns 200, artifacts general.md, merged.md — 2026-12-17T16:39:28Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5920fa2d-a324-41a7-94d3-5fdb6d53c94b, max-turns 500, Done — 2026-12-17T17:12:19Z
- Review oracle: general, effort 3, grok, print mode, 2026-12-18. Round 2 left M3 open. M1 and M2 verified fixed. Disposition pending a fix pass.
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d25ee0bf-1a21-423e-af74-a45aad17fd49, max-turns 500, Done — 2026-12-17T17:31:52Z
- Review oracle: general, effort 1, grok, print mode, 2026-12-18. Round 3 verified M3 fixed. M1 and M2 stay fixed. Disposition clean.
- Implement oracle: implement-fix-4 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d9465347-4f8f-4555-950d-c66adcdcc515, max-turns 500, Done — 2026-12-17T18:08:32Z
- Review oracle: general, effort 1, grok, print mode, 2026-12-18. Round 4 verified the CI test delta. M1, M2, and M3 stay fixed. Disposition clean.
- Installed ganda changed during this walk: was 12288 bytes cd1a235963488873b624c3cf8af0009c2672066bcdb7f89c54dad6ce161ad22e; now 12288 bytes b36401937a733bde274e4cdef34a893d529a63418816ae807e763ad777d1e6f5
