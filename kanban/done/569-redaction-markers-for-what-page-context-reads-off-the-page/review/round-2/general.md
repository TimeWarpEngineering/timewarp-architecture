# Round 2 — general
**Date:** 2026-12-05
**Scope reviewed:** Fix delta since review round 1 (`cc610cff6..HEAD`): `ProfilePage.razor` status sentence, `PrincipalsPage.razor` Email cell, the page_context redaction test (personal key probe and `/Admin/Principals`), and the six evidence screenshots named for this round. Compared with the original task and with the updated `## Goal (implementer restatement)`.

## Summary

M1 and M2 are fixed. The profile status sentence wraps the key suffix in `data-agent-secret` in the configured sentence and in the needs-replacement tail, and "No key stored." stays plain text. The principals Email cell is the same kind of span as the detail page. The recorded fix-pass build and the 2/2 redaction test cover that delta: the test saves a personal key, asserts the suffix is absent from page_context on `/Profile`, and runs the real `page-surface.js` walk over the rendered xAI section because the 2000-character summary cap ends before it. It also opens `/Admin/Principals` and asserts the list email is absent. The screenshots still show the suffix and the email to a person, which is what an attribute marker does. No new defect on the fix delta.

## Issues

<!-- None. Prior M1 and M2 stay fixed. -->
