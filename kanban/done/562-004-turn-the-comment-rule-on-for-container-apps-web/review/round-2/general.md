# Round 2 — general
**Date:** 2026-12-04
**Scope reviewed:** the fix delta since round 1, commit 3563b21ca ("fix(web): fold the constraints the
comment strip dropped"), 123 product files. Also the whole branch's added comment lines
(`git diff 091a7675a..HEAD -- source tests`), scanned for the classes round 1 named.

## Summary

The fix pass does what round 1 asked for in the places round 1 named. All six dropped constraints are
now in Design and name real members. The extra SPA-state folds are accurate: `PrincipalIdOf`, `Handler`
with `CrossSliceReference`, `SignOutAsync` with `JSDisconnectedException`, `JsonSerializable` with
`TypeInfoPropertyName`, and `Cancelled`. Type-level `[Description]` is gone from every non-schema type.
The only ones the branch adds now are on `Entry` and `IUserXaiApiKeyStatus`. No added comment line is
over 120 characters; the longest is 119. Round 1's named examples of history, stray spaces, and status
codes are repaired. But the fix covered the named examples, not the whole class. Folded `Member:` lines
still carry a round/finding id and task or RFC ids. Strip artifacts (` .`, `(/149)`, `104 decision 1 /:`)
are still in the branch. One reworded sentence now says the opposite of what it meant.

## Issues

### Issue 1 — Severity: suggestion (carries round 1 M2)
- File: source/container-apps/web/projects/web-server/program.cs:59
- Description: Folded Design lines added by this task still carry ids. The Goal restatement says
  "Folded Design text names the current rule, without a round or finding id", and the parent list
  deletes any task number. Remaining:
  - `program.cs:59` — `Main: R2-1: pass the REAL host environment…`. R2-1 is a review finding id.
  - `web-server-authentication.cs:24` — `ConfigureServices: /003/006: permission-centric policies…`.
    This is what is left of `Task 182-002/003/006`.
  - `web-server-authentication.cs:39` — `AddAuthenticationSchemes: RFC 219 D10: identity-session is
    always DefaultScheme.`
  - `web-server-authentication.cs:44` — `…so the SPA and task-153 client flow can run…`.
- Suggestion: Drop the ids. Example: `Main: pass the real host environment explicitly…`, and
  `ConfigureServices: permission-centric policies…`. Name the rule, for example
  `identity-session is always DefaultScheme`, and `so the SPA client sign-in flow can run`.
- Status: open

### Issue 2 — Severity: nit (carries round 1 M4)
- File: source/container-apps/web/platform/abuse/abuse-rate-limiting-tests.cs:21
- Description: The stripped `(NNN)` / `(task NNN)` text still leaves broken prose in lines this
  branch changed:
  - `abuse-rate-limiting-tests.cs:20-21` — `…Edge rate limits are out of scope` then a line that begins
    `// . Isolated HttpClient…` (was `(104-023).`).
  - `principal-role-assignment-entity-type-configuration-infrastructure.cs:6` — `principals/credentials . Literal`.
  - `entra-account-linker-application.cs:8` — `foreign-id oracle . Revoked`.
  - `permission-requirement-authorization-server.cs:9` — `expand roles . Never calls`.
  - `get-profile-tests.cs:14` — `GetProfile (/149):` (was `(tasks 148/149)`).
  - `identity-progressive-profile-gate-tests.cs:13` — `Pins locked 104 decision 1 /:` (was
    `104 decision 1 / task 205:`). This is also a task id left in.
  - `passkey-sign-in-method-gate-application.cs:6-7` — the rewrap leaves a short line,
    `// the refusal runs before`, then `// validation and before the handler.`
- Suggestion: Remove the orphan ` .` and `(/149)`, and reword the "Pins" line as the rule it pins.
  Re-flow the passkey gate paragraph. The added-line search `\s[.]\s|\(/|/:` finds them all.
- Status: open

### Issue 3 — Severity: suggestion (new)
- File: source/container-apps/web/features/browser-logs/forward-browser-logs/forward-browser-logs-contracts.cs:11
- Description: The rewording of `fail-closed outside Development/Testing (404)` now reads "the
  handler is fail-closed outside Development and Testing, where it returns 404". "where" attaches to
  "Development and Testing", so the sentence says the endpoint returns 404 in Development and Testing.
  That is the opposite of the posture, which is 404 everywhere else. This is a security-posture
  statement on an anonymous endpoint.
- Suggestion: "Outside Development and Testing the handler returns 404 (fail-closed), and it is rate
  limited, so the anonymous surface is dev-only."
- Status: open

## Re-verified (fixed)

- Round 1 M1: all six are folded. `complete-agent-chat-contracts.cs` (`MatchesSignature`, `FitsBudget`),
  `ask-reference-state.session-changed.cs` (`PrincipalIdOf`), `profile-state.sign-out.cs` (`Handler`),
  `web-spa/global-usings.cs` (`System.Net`), and `web-server/global-usings.cs` (postgres block). Each
  member name was checked against the code.
- Round 1 M3: the branch's added `[Description(` lines are only `IUserXaiApiKeyStatus` and
  `Entry`. Member-level attributes on `PermissionPolicyRegistration` and `FeedbackStatusRules`
  were already there before this branch.
- Round 1 M5: no added `//` line is over 120 characters (max 119). `FindRepoRoot` says "current
  working directory".
- Round 1 M2 and M4 are fixed only for the named examples. What remains is Issues 1 and 2.

## Not findings (checked)

- Fix-pass gate record: `dev build`, the touched standalone runfiles, and `ganda repo audit` are
  recorded. `dev template-smoke --matrix` was not re-run. The fix pass only edits comment text inside
  regions or adds a region above `global using` lines, and it does not touch or sit next to any
  `#if` line. CI runs the default smoke per PR, so this is not a finding.
- The Open Questions entry in `web-spa/global-usings.cs` (`Q1 (2026-12-04, review)`) is the
  CssBuilder follow-up round 1 asked to move. A date on an Open Question is that region's format.
- No targeted command was run.
