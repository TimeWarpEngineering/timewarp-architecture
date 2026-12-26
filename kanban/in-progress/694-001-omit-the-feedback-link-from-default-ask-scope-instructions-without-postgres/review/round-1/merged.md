# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 57a551616f05e9c5eefac47f81ce9a07c4dc7fa4..d0fb47dc1ea68d4cf1637c61fefc00a807d908f4
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: kanban/in-progress/694-001-omit-the-feedback-link-from-default-ask-scope-instructions-without-postgres/work.md:34

Violation. The variant this task exists to fix was never compiled or tested, yet the checklist item "Test both variants for agreement between the relay and settings" is ticked. Trigger (produced): every app generated with --postgres false. The #else branches in assistant-scope-instructions-details-contracts.cs and ai-chat-upstream-scope-tests.cs are not compiled in this repository, because web-contracts and web-server-integration-tests define postgres. Results says the generation was "a source check, not a full generated-app run". AGENTS.md requires `dev template-smoke --matrix` for #if flag changes, and no smoke run is recorded. Impact: pull request CI smokes only the default variant, so a break in the no-Postgres app would first show in the nightly after merge, which is the failure class parent task 694 fixed. Fix: run `./bin/dev template-smoke --variant SmokeNoPostgres --app-tests` (this includes ai-chat-upstream-scope-tests.cs) and the default `./bin/dev template-smoke`, or dispatch workflow.yml in nightly mode on this branch, then record the results under How to validate. If the unrelated kanban task 131 template failure affects the packed template too, record that. Recurrence: the existing nightly matrix covers it after merge.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-identity/settings/scope-instructions-rules.cs:47

Opportunity. Delete the one-argument Effective(string? stored). After this change its only callers are the four assertions in tests/libraries/timewarp-identity-tests/site-settings-assistant-scope-tests.cs:25-28; the relay uses the two-argument overload. Trigger: any later caller that picks the shorter overload in a no-Postgres app. Impact: it silently falls back to the Feedback text and brings back this bug, and the Design claim that Effective is the one place the choice is made no longer holds. Fix: remove the overload and have the identity tests pass a default explicitly, covering both Default and DefaultWithoutFeedback. Breaking the package API is fine here. Recurrence: with a required default argument, the compiler makes every caller name its variant default.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/libraries/timewarp-identity/settings/site-settings.cs:44

Opportunity. Design regions are stale or silent about the variant split. site-settings.cs:44 still says empty "means ScopeInstructionsRules.Default", which is false in a no-Postgres app. scope-instructions-rules.cs:10-13 says a later change to Default reaches every unedited site and does not mention DefaultWithoutFeedback, or that only Default is the wording task 509 measured. assistant-scope-instructions-details-contracts.cs:1-12 does not say why AssistantScopeDefaults lives in the app: the shared TimeWarp.Identity package has no postgres flag, and the Feedback page ships only with Postgres. Impact: a reader of these regions could wire a new caller to the wrong default. Fix: say in site-settings.cs that empty means the app's default, describe both constants and the unmeasured status of the shorter one in scope-instructions-rules.cs, and add the reason for the #if to the contracts file's Purpose and Design. Recurrence: none needed beyond the tw-agent-context-regions maintenance rule.

## Reviewer summary

Round 1 review of task 694-001 at d0fb47dc1. The product logic is correct by reading. AssistantScopeDefaults.Instructions is chosen once in web-contracts, and the relay (AnswerScope.InstructionsFor), GetSiteSettings and UpdateAssistantScopeInstructions all use it. The Postgres string is the same text as before. The no-Postgres string ends at "suggest one thing you can do here.", and explicit site text still takes precedence. The implementer's restated goal matches the task, so I recorded no misread.

Three findings are open:
- M1 (bug): the no-Postgres variant was never compiled or tested. The record says only a source check was done, and pull request CI does not build that variant.
- M2 (suggestion): the one-argument ScopeInstructionsRules.Effective has no production caller left and still falls back to the Feedback text.
- M3 (nit): Design regions still name ScopeInstructionsRules.Default as the meaning of empty text, and none explains the variant split.

I ran no build, test, audit or smoke gates. I read the diff, call sites, project constants, template.json, the workflow and the recorded results. No evidence screenshots were listed for this round.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
