# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 9ee41db89e778b782971c75542a5fd19f2cd1d76..1e6e9ec0189d9108fcebfdc97e42e41cba122028
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs:152

Opportunity. Shorten cut text and tool results to a bare 16,000-character prefix, so the model could treat a partial feedback list as complete. Fixed in b788c85df: Shorten now appends TruncationMarker ("\n[The rest was too long to send.]") and reserves its length, so the field stays within MaxMessageTextLength. The surrogate-pair check moved to the new cut point, the whitespace-only special case is gone, and the Design region states the reason. The updated relay test in ask-rejection-tests.cs asserts the exact cut, the marker and the length limit for user text, assistant text and a tool result, with an emoji spanning the cut in the user text.

## Reviewer notes

Reviewed the delta since round 1 (9ee41db89..1e6e9ec01): the Shorten change and Design note in relay-chat-client.cs, the updated relay test in ask-rejection-tests.cs, and the fix-pass record in work.md. The cut index is correct: prefix plus marker is at most 16,000 characters, and a high surrogate at the cut is dropped whole. Shortening still runs before the turn and total budget checks, so the marker is counted in the total. The marker also keeps a cut field from being blank, so removing the old whitespace case is safe. The test change is stricter than before and its new expected values follow the stated behaviour change, so no check was weakened. A search of source, tests and skills found no other code or test that relies on the old cut shape. The recorded build, AskRejection run and audit cover the fix. M1 is fixed and there are no new findings.
