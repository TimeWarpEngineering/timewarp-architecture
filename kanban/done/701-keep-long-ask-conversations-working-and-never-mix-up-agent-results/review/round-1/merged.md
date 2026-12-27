# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 96ba26e875ed4334fcd788412c6e3e655fd965d8..9ee41db89e778b782971c75542a5fd19f2cd1d76
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs:152

Opportunity. Shorten cuts text and tool results to a bare 16,000-character prefix, and nothing in the turn tells the model it was cut. Only the person sees the OutcomeNotification. Trigger (produced): a tool result over MaxMessageTextLength. ListMyFeedback serializes every filing with no cap, and OpenFeedback returns the body plus an uncapped thread. Impact: before this change that request failed with a visible error. Now the model receives JSON that stops mid-record and can answer a count or a 'did I report X' question as if the list were complete. The same file already avoids this for pictures: OmittedPictureText exists 'so the model knows one existed'. Fix: when Shorten cuts, append a short constant marker (for example '\n[Cut here: the rest was too long to send.]') and reserve its length, so prefix plus marker stays within MaxMessageTextLength. Keep the surrogate-pair check at the new cut point. The marker also makes the separate whitespace-only '…' case unnecessary. Add the reason to the Design region. Recurrence: change Relay_Shortens_Text_And_Results to assert that each shortened field ends with the marker and is no longer than MaxMessageTextLength. The scripted API already runs the contract validator on the command.

## Reviewer summary

I reviewed 9ee41db89 against the task, the implementer's restatement and the two challenge reports (RR-spa-app-02 and RR-spa-app-05). The restatement matches the task, so there is no misread to record.

Both fixes work as read:
- **Long conversations:** the relay shortens each text and tool result, then drops whole exchanges from the oldest end. It stops when the turn limit and the validator's own character total both hold, counting instructions and tool declarations. A tool call stays with its result and its picture turn.
- **Mixed results:** each agent call now has its own result holder, and an action dispatched outside an agent call has none to write to.

One suggestion is open (M1). When text or a tool result is cut at 16,000 characters, the person sees a notice but the model gets a bare prefix with nothing saying it was cut. Before this change an oversized feedback list failed with an error. Now the model can answer from a partial list as if it were complete.

I ran no build, tests or audit. The recorded results cover the change: `dev build` clean, 8 AskRejection tests and 64 CatalogAgent tests passed, and the audit had 0 failures and 2 warnings.

Two things I did not raise as findings:
- The shorter-history notice comes back on the next request after someone dismisses it. Identical notices collapse into one bar, and the task asks for the person to be told.
- When one tool message carries several results, `ToTurn` keeps only the last. That was there before this change.

## Reviewer detail

fix pass needed for open findings M1
