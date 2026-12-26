# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 57a551616f05e9c5eefac47f81ce9a07c4dc7fa4..d0fb47dc1ea68d4cf1637c61fefc00a807d908f4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: kanban/in-progress/694-001-omit-the-feedback-link-from-default-ask-scope-instructions-without-postgres/work.md:34

Violation. The variant this task exists to fix was never compiled or tested, yet the checklist item "Test both variants for agreement between the relay and settings" is ticked. Trigger (produced): every app generated with --postgres false. The #else branches in assistant-scope-instructions-details-contracts.cs and ai-chat-upstream-scope-tests.cs are not compiled in this repository, because web-contracts and web-server-integration-tests define postgres. Results says the generation was "a source check, not a full generated-app run". AGENTS.md requires `dev template-smoke --matrix` for #if flag changes, and no smoke run is recorded. Impact: pull request CI smokes only the default variant, so a break in the no-Postgres app would first show in the nightly after merge, which is the failure class parent task 694 fixed. Fix: run `./bin/dev template-smoke --variant SmokeNoPostgres --app-tests` (this includes ai-chat-upstream-scope-tests.cs) and the default `./bin/dev template-smoke`, or dispatch workflow.yml in nightly mode on this branch, then record the results under How to validate. If the unrelated kanban task 131 template failure affects the packed template too, record that. Recurrence: the existing nightly matrix covers it after merge.

### M2 — Severity: suggestion — Status: open

- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:47

Opportunity. Delete the one-argument Effective(string? stored). After this change its only callers are the four assertions in tests/libraries/timewarp-identity-tests/site-settings-assistant-scope-tests.cs:25-28; the relay uses the two-argument overload. Trigger: any later caller that picks the shorter overload in a no-Postgres app. Impact: it silently falls back to the Feedback text and brings back this bug, and the Design claim that Effective is the one place the choice is made no longer holds. Fix: remove the overload and have the identity tests pass a default explicitly, covering both Default and DefaultWithoutFeedback. Breaking the package API is fine here. Recurrence: with a required default argument, the compiler makes every caller name its variant default.

### M3 — Severity: nit — Status: open

- Location: source/libraries/timewarp-identity/settings/site-settings.cs:44

Opportunity. Design regions are stale or silent about the variant split. site-settings.cs:44 still says empty "means ScopeInstructionsRules.Default", which is false in a no-Postgres app. scope-instructions-rules.cs:10-13 says a later change to Default reaches every unedited site and does not mention DefaultWithoutFeedback, or that only Default is the wording task 509 measured. assistant-scope-instructions-details-contracts.cs:1-12 does not say why AssistantScopeDefaults lives in the app: the shared TimeWarp.Identity package has no postgres flag, and the Feedback page ships only with Postgres. Impact: a reader of these regions could wire a new caller to the wrong default. Fix: say in site-settings.cs that empty means the app's default, describe both constants and the unmeasured status of the shorter one in scope-instructions-rules.cs, and add the reason for the #if to the contracts file's Purpose and Design. Recurrence: none needed beyond the tw-agent-context-regions maintenance rule.

## Reviewer notes

Reviewed the product and test diff from 57a551616 to d0fb47dc1 against the task and the implementer's restated goal, which agree. Traced the default from ScopeInstructionsRules through AssistantScopeDefaults to the relay, both settings responses and the AI page, which shows DefaultScopeInstructions from the response. No production path still reads ScopeInstructionsRules.Default directly except the postgres branch of AssistantScopeDefaults and the unused one-argument Effective overload. The Postgres text is unchanged and explicit site text still takes precedence. The postgres constant is defined in web-contracts and web-server-integration-tests, so the monorepo compiles the matching branches. The reset test compares the relay output with the settings response, and the relay test expects /Feedback only with Postgres. The new identity constant ships at 2.0.0-beta.47; the newest local release tag is beta.46. Open points are the missing build and test evidence for the no-Postgres variant (M1), an unused overload that keeps the old fallback (M2) and stale Design regions (M3).
