# DNSSEC guide: re-enable when the Cloudflare Registrar DS push stalls

## Description

`skills/tw-deploy/references/dns-aid-and-dnssec.md` and the 575-002 runbook say that under
Cloudflare Registrar, enabling DNSSEC publishes the DS at the registry automatically. On
`timewarp.work` (2026-12-08/09) it did not. Cloudflare showed "DNSSEC is pending while we
automatically add the DS record on your domain" for about 9 hours, and RDAP
(`https://rdap.nic.work/domain/timewarp.work`) showed `delegationSigned: false` with no registry
change since April. Steven pressed **Cancel Setup** and re-enabled DNSSEC. The DS reached `.work`
within minutes, Cloudflare went `active`, and DoH returned `AD: true` on every `_agents` record.

Steven, 2026-12-09: "cancel and re-enable worked and it only took a few minutes... waiting 24 hours
is a waste of time."

## Requirements

- The guide and runbook state that the automatic DS push can stall, and how to detect it:
  `cf dns dnssec get` still `pending`, and the registry's RDAP `secureDNS.delegationSigned` is
  `false` (show the RDAP command next to the DoH checks).
- Remedy: if it is still pending after about an hour and the registry has no DS, Cancel Setup and
  re-enable DNSSEC. No 24-hour wait.
- Safety rule: cancel only while RDAP shows `delegationSigned: false`. Once a DS is at the
  registry, cancelling can make validating resolvers return SERVFAIL for the whole zone.
- Escalation: if a re-enable also stalls, open a Cloudflare support ticket with the TLD, the RDAP
  result and the DS from `cf dns dnssec get`.
- `dev lint-skills` clean.

## Goal (implementer restatement)

Make the DNSSEC step in the tw-deploy guide and the 575-002 `arch.timewarp.work` runbook stop
promising that Cloudflare Registrar always pushes the `DS` by itself. Both must say:

- The push can stall. Detect it with `cf dns dnssec get` still `pending` and the registry RDAP
  `secureDNS.delegationSigned` still `false`. The RDAP command sits beside the DoH checks.
- Remedy: after about an hour of `pending` with no `DS` at the registry, Cancel Setup and
  re-enable DNSSEC (minutes, not a 24-hour wait).
- Safety: cancel only while RDAP shows `delegationSigned: false`; with a `DS` at the registry,
  cancelling can make validating resolvers SERVFAIL the whole zone.
- Escalation: if the re-enable also stalls, open a Cloudflare support ticket with the TLD, the
  RDAP result, and the `DS` from `cf dns dnssec get`.

Done when both docs carry that text and `dev lint-skills` is clean. No code change.

## Checklist

- [x] Guide updated (`skills/tw-deploy/references/dns-aid-and-dnssec.md`)
- [x] Stall detection, remedy, safety rule and escalation in the runbook steps
- [x] `dev lint-skills`

## Results

The DNSSEC step in `skills/tw-deploy/references/dns-aid-and-dnssec.md` no longer says Cloudflare
Registrar always publishes the `DS` by itself. A new "When the Cloudflare Registrar DS push
stalls" subsection gives the detection (`cf dns dnssec get` still `pending` plus registry RDAP
`secureDNS.delegationSigned` `false`), the remedy (after about an hour, Cancel Setup and re-enable
DNSSEC, no 24-hour wait), the safety rule (cancel only while RDAP shows `delegationSigned` `false`;
cancelling on Cloudflare Registrar keeps the zone signed while the `DS` is withdrawn, but the
re-enable can change the key tag, and a registry still holding the old `DS` can SERVFAIL the whole
zone, so with a `DS` present the operator waits for `active` instead), and the escalation
(Cloudflare support ticket with the TLD, the RDAP result, and the `DS`). Step 3 now shows the RDAP
command beside the DoH checks and says how to read it. The 575-002 `arch.timewarp.work` runbook
(`kanban/done/575-002-…/runbook-dns-aid.md`) gets the same content as numbered steps in step 1
("If it stays pending", using `https://rdap.nic.work/domain/timewarp.work`), replacing its
"more than a day" advice, plus the RDAP line in step 3. Docs only; no code change.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (includes `check-client-names`).
- `./bin/dev lint-skills`: 17 skills linted, 17 passed; skill specs lint clean.
- No test files touched or covering this change (Markdown only).

Review round 1 fix pass (M1): the safety paragraph in both files no longer says cancelling removes
the zone's signatures or that `pending` with a `DS` present is a wait for the parent `DS` TTL. It
now follows Cloudflare's DNSSEC states (disable keeps RRSIG/DNSKEY while the `DS` is withdrawn):
the SERVFAIL risk is a re-enable with a new key tag while the old `DS` is still at the registry,
the wait is until `cf dns dnssec get` shows `active`, and the `DS` TTL is kept only as why a
resolver can still lack `AD`.

- Fix pass `./bin/dev build`: PASS, 0 errors, 0 warnings.
- Fix pass `./bin/dev lint-skills`: 17 skills linted, 17 passed; skill specs lint clean.

Review disposition (round 2, 2026-12-09): clean. Roster general. Round 1 effort 2 (201 lines); round 2 effort 1 (121 lines). Final counts: bug 1 fixed, 0 open, 0 wontfix; suggestion 0; nit 0. M1 stays fixed. The fix delta adds no new finding. No wontfix and no escalation. The `## Goal (implementer restatement)` matches the original requirements (no misread). Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

- Smoke: read `skills/tw-deploy/references/dns-aid-and-dnssec.md` step 1 and step 3, and
  `runbook-dns-aid.md` step 1 "If it stays pending" and step 3.
- Expect: each names the `pending` + `delegationSigned: false` detection with the RDAP command,
  the about-an-hour Cancel Setup / re-enable remedy, the cancel-only-while-unsigned safety rule
  (SERVFAIL from a changed key tag against the old `DS`; with a `DS` present, wait for `active`),
  and the support-ticket escalation (TLD, RDAP result, `DS`). Neither says cancelling removes the
  signatures.
- Smoke: `curl -sL https://rdap.org/domain/timewarp.work | jq '.secureDNS'`.
- Expect: an object with `"delegationSigned": true` (the command shape the docs show works).
- Smoke: `./bin/dev lint-skills`. Expect: all skills pass.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ee71df57-448f-459c-9880-44f76f3f093f, max-turns 500, Done — 2026-12-09T09:40:15Z
- Review round 1: grok (xAI), session 01a25a2c-d713-7242-8187-566585d3100c, ganda session 1574551, effort 2, roster general, 2026-12-09. Open finding M1. Artifacts: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`. Disposition not written (open count is 1).
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a2c-d713-7242-8187-566585d3100c, max-turns 120, artifacts general.md, merged.md — 2026-12-09T09:47:53Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1a0f6fb0-e1fb-4e8c-ac5c-fb8c5f831810, max-turns 500, Done — 2026-12-09T09:51:30Z
- Review round 2: grok (xAI), session 01a25a37-24cb-7512-baa0-b3b01589b2c0, effort 1, roster general, 2026-12-09. M1 re-verified fixed. No new findings. Artifacts: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`. Outcome clean.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
