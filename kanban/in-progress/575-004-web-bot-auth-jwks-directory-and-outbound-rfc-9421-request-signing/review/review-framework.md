# Review framework

## Budget (by-diff)

- Lines changed: 1354
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope (round 1, added by the review oracle)

**Date:** 2026-12-10
**Host task:** kanban/in-progress/575-004-web-bot-auth-jwks-directory-and-outbound-rfc-9421-request-signing/
**Diff scope:** branch `task/575-004-web-bot-auth-jwks-directory-and-outbound-rfc-9421` vs `master` (merge base), commits `1f4597dac..135006c8f`.
**Plan / brief:** task.md `## Requirements` and `## Goal (implementer restatement)`. Ed25519 key options and key source, `GET`/`HEAD /.well-known/http-message-signatures-directory`, `WebBotAuthSigningHandler` + `.AddWebBotAuthSigning()`, discovery docs, tests.
**Effort:** 3, roster axis general (one general reviewer, run by the review oracle).
**Reviewer roster:** general
**Session IDs:** review oracle Claude Opus 5.5 (claude-opus-5-5), headless `ganda task work` review node.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
