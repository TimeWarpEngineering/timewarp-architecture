# Let a linked person revoke an approved agent link

## Description

A person can approve or deny an agent's link request on the Agent links page (`features/agent-links`, `AgentLinksPage.razor`), but approve and deny work only from Pending (`agent-human-link-domain.cs`). Once approved, the linked person has no way to undo it. If a linked agent's key leaks, today only the agent itself (`revoke-credential`) or an administrator (`set-principal-agent-scopes`) can act. OAuth users can revoke an app's access themselves; our linked person should have the same kill switch. (Steven, 2026-12-11, archived 575-005 `## Declined`.)

## Requirements

- New transition Approved → Revoked on the AgentHumanLink aggregate, callable only by the link's human (session auth), recorded with a timestamp. A revoked pair may be requested again (same as Denied).
- New contract `agent-human-links.revoke` (`POST api/agent-links/{AgentHumanLinkId}/revoke`), human session only.
- Revoking can also stop the agent: offer the person a second, explicit action "Revoke the agent's keys" that revokes every active agent-key credential of that agent principal and invalidates its outstanding agent tokens. Decide whether that action is allowed for any linked human or only when the agent has exactly one approved link, and record the decision in a Design region (an agent linked to two people must not be killable by one of them without that being the chosen rule).
- Agent links page: an Approved row shows Revoke; the confirmation names what happens.
- `GetHumanUx` refuses a revoked link. `auth.md` and the `timewarp-identity` skill describe revocation.
- EF migration for the new status and timestamp.

## Acceptance criteria

- [x] A linked person revokes an approved link from the page; the agent's `GetHumanUx` call then fails.
- [x] The key-revoke action, under the recorded rule, makes the agent's next API call with its existing token return 401.
- [x] Only the link's human can revoke; another human or the agent gets 403/404.
- [x] Domain, handler, and page tests; `./bin/dev build`, targeted tests, `dev template-smoke` green.

## Goal (implementer restatement)

A person who approved an agent's link has no undo today. Give them one, and an optional kill switch for the agent itself.

- The link aggregate gets a fourth state, Revoked, reachable only from Approved, stamped with `RevokedAt`. A revoked pair can be requested again, like a denied one. EF migration adds the column.
- New contract `agent-human-links.revoke` (`POST api/agent-links/{id}/revoke`), human session only. Only the link's human may call it: another human gets 403, an agent bearer gets 401/403 at the scheme, an unknown id 404, a non-Approved link 409.
- The same command carries an explicit `RevokeAgentKeys` flag (the page's second button). It revokes every active agent-key credential of the agent and the agent's existing bearer tokens stop working on the next call (401). Rule, recorded in the handler's Design region: allowed only when no other human holds an Approved link to that agent; otherwise 409 and nothing changes.
- Token cut-off: the web bearer handler rejects a token whose issuing credential is missing or revoked (today it only checks the principal).
- Agent links page: an Approved row shows Revoke; a confirmation block says what each choice does (link only, or link and the agent's keys).
- `GetHumanUx` keeps refusing anything not Approved, so a revoked link fails. `auth.md` and the `timewarp-identity` agent skill describe revocation.

Done when: domain, handler, and page tests cover the above, plus an end-to-end test where the old token gets 401 after the key revoke; `./bin/dev build` and the targeted tests are green.

## Results

A person who approved an agent's link can now take it back. The link aggregate gains a Revoked state (only from Approved, stamped with `RevokedAt`, new EF migration `AddAgentHumanLinkRevokedAt`), and the new contract `agent-human-links.revoke` (`POST api/agent-links/{id}/revoke`, human session only) lets only the link's human revoke it; `GetHumanUx` then answers 409 and the pair can be requested again. The same command takes an explicit `revokeAgentKeys` flag, the page's second button, which revokes every active agent key of that agent; the success bar says "Revoked 1 agent key." or "Revoked N agent keys.". The rule, recorded in `RevokeAgentHumanLink.Handler`'s Design region: this is allowed only when no other human holds an Approved link to the agent; otherwise it is 409 and nothing changes. To make the key revoke actually stop the agent, the web bearer handler now re-reads the credential a token was issued from and returns 401 when it is missing or revoked (before, a revoked key's tokens lived to expiry). The api-server handler got the same check, failing only on a credential it holds as revoked, since its in-memory store usually lacks the row. The Agent links page shows Revoke on Approved rows, with a confirmation block that says what "Revoke link" and "Revoke link and the agent's keys" each do. `auth.md`, `llms.txt`, and the `timewarp-identity` agent skill describe revocation (the skill's index digest is updated).

Evidence: [evidence/agent-links-page.png](evidence/agent-links-page.png) route `/AgentLinks` principal new passkey Member, look at the revoke confirmation. [evidence/agent-links-page-revoked.png](evidence/agent-links-page-revoked.png) route `/AgentLinks`, look at the success bar and the Revoked row. Captured with a temporary Playwright script on the in-memory host (not committed).

Notes for review:
- The EF scaffolder (`dev db add-migration`) fails loading the compile-only `TimeWarp.Ramani.Classes` assembly, so the migration, designer and snapshot edit are hand-written, like `20261211040000_RenameSiteSettingsByokMode`.
- Pre-existing, not changed here: the pair index filter in `AgentHumanLinkEntityTypeConfiguration` still names the column `"Status"`, but the `RenameTypeStemColumns` migration renamed it to `AgentHumanLinkStatus`. Postgres rewrote the predicate on rename, so migrated databases are fine; an `EnsureCreated` database would not be.
- The web bearer handler now does one credential read per request in addition to the principal read.

Gates:
- `./bin/dev build`: PASS, 0 errors, 0 warnings (final tree, rerun in the audit fix pass).
- `./bin/dev test source/container-apps/web/features/agent-links/agent-human-link-tests.cs`: PASS 14/14 (adds Revoke domain and store cases).
- `./bin/dev test source/container-apps/web/features/agent-links/revoke-agent-human-link/revoke-agent-human-link-tests.cs`: PASS 8/8 (audit fix pass: the `#:property NoWarn` suppression line is removed; IDE0007 and IDE0021 fixed with `var` and a block-bodied constructor).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-links-page-revoke-tests.cs`: PASS 6/6 (fix pass M1: adds the 1-key and 2-key success bar cases).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-revoke-tests.cs`: PASS 2/2.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs`: PASS 5/5 (covers the changed bearer handler).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/credential-revoke-tests.cs`: PASS 8/8 (covers the changed bearer handler).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`: PASS 25/25 (skill digest and discovery docs).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/credential-add-tests.cs`: PASS (CI fix pass: the rotation test now expects 401 on the revoked key's token and lists credentials with a token issued from the new key via the new `CredentialCeremonyHelpers.IssueAgentTokenAsync`).
- `./bin/dev test --project web-server-integration-tests`: PASS 609/609, 0 failed (CI fix pass, whole project, as the resume note asked; the other post-revoke calls in that project use cookie sessions, which the bearer change does not touch).
- `./bin/dev build`: PASS, 0 errors, 0 warnings (CI fix pass tree).
- `./bin/dev template-smoke`: SUCCEEDED.
- `./bin/dev deps check`: not run, no package reference changed.

### How to validate

Smoke: `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/agent-links/agent-link-revoke-tests.cs source/container-apps/web/features/agent-links/revoke-agent-human-link/revoke-agent-human-link-tests.cs tests/container-apps/web/web-spa-integration-tests/features/agent-links/agent-links-page-revoke-tests.cs`

Expect: all pass. The end-to-end file registers an agent key and token, links it to a passkey human, approves, then shows another human gets 403, the agent bearer gets 401 on the revoke route, the human's revoke with `revokeAgentKeys: true` returns `Revoked` with one key revoked, and the agent's old token then gets 401 on `/api/identity/agent/me`. Its second case revokes the link only: the token still works and `human-ux` returns 409. By hand: `dev run`, sign in, seed or request an agent link, approve it on `/AgentLinks`, click Revoke and read the two choices, as in evidence/agent-links-page.png.

### Review disposition

Round 3, effort 3, roster general. Outcome clean. Final counts: bug 0, suggestion 0, nit 1 fixed (M1), open 0. No wontfix and no escalation. The goal restatement matches the task. No misread. Round 3 re-read the revoke path and the CI fix in `credential-add-tests.cs`: the rotation test still asserts one active key and now also asserts the old token gets 401, using a token from the new key. That is the intended bearer behavior, recorded above, and it is not a weakened check. Artifacts: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`. Rounds 1 and 2 stay in place. Gates were not re-run in review. The recorded build, targeted tests, the whole `web-server-integration-tests` project (609/609), and template-smoke cover the change, including the rotation-test fix. `evidence/agent-links-page-revoked.png` still shows the pre-fix "key(s)" sentence. The current copy is the one the page tests assert.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 82690ae1-0e8b-46b1-bb47-722f9a2f1df1, max-turns 500, Done — 2026-12-11T16:06:58Z
- Review oracle: Grok, session 01a265db-9fdc-7b50-8d26-93519142aadc (2026-12-11). Round 1, effort 3, roster general. Open nit M1. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a265db-9fdc-7b50-8d26-93519142aadc, max-turns 200, artifacts general.md, merged.md — 2026-12-11T16:14:33Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9f1576c9-8970-4910-872e-dca15f94cee0, max-turns 500, Done — 2026-12-11T16:19:27Z
- Review oracle: Grok, session 01a265e7-0b59-75d0-9209-ab815c92a028 (2026-12-11). Round 2, effort 3, roster general. Disposition clean. M1 fixed, no new findings. Artifacts: `review/review-framework.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- Review oracle: Grok, session 01a26740-5961-78d2-a846-5e084d407ae3 (2026-12-12). Round 3, effort 3, roster general. Disposition clean. M1 still fixed, no new findings. Artifacts: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a265e7-0b59-75d0-9209-ab815c92a028, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-11T16:26:11Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 882bc14c-8edc-4af8-81c0-a6d22eb1b760, max-turns 500, Done — 2026-12-11T22:36:36Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26740-5961-78d2-a846-5e084d407ae3, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-11T22:42:58Z

## Blocked

2026-12-11: fix pass needed for open findings M1

## Parked

2026-12-11 at merge: PR #800 CI is red; refusing merge. check 'ci (integration)' (run 48826065133) concluded failure.

No failing command output.

## Resume note (2026-12-11): review round 1 blocked on M1 (nit) — fixed in fix pass

Fix M1 from `review/round-1/merged.md`: in `agent-links-state.revoke.cs:76` pluralize the success text from `RevokedAgentKeyCount` ("Revoked 1 agent key." / "Revoked 2 agent keys.") and drop "(s)". Add or update the page test that asserts the text for 1 and for more than 1. Mark M1 fixed with a disposition note, then continue the walk (review, PR, merge).

## Review

- Round 2: Done
- Round 3: Done
## Resume note (2026-12-12): ci (integration) red on PR #800, twice

Failing test: `tests/container-apps/web/web-server-integration-tests/features/identity/credential-add-tests.cs`, `CredentialAdd_.Returns_.Ok_With_One_Active_Key_Given_Rotation_Adds_New_Then_Revokes_Old` (line ~261). `ArgumentNullException (credentials)` while deserializing `GetCredentials.Response`.

Cause: this task's bearer handler now rejects a token whose issuing credential is revoked ("Issuing credential not found or revoked."). The test revokes the original key, then lists credentials with the token the original key issued, gets 401, and deserializes the empty body. The new behavior is intended (revoked keys stop their tokens on the next call).

Fix: in that test, after revoking the original key, issue a token with the new key (`CredentialCeremonyHelpers` already has the token ceremony) and list credentials with it; also assert the old token now gets 401. Check the rest of the identity and agent-link integration tests for the same pattern (a call after revoking the issuing credential). Run the whole `web-server-integration-tests` project, not only targeted files, before finishing.
