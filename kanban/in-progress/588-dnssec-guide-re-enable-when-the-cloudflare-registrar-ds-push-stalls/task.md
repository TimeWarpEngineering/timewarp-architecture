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
DNSSEC, no 24-hour wait), the safety rule (cancel only while RDAP shows `delegationSigned` `false`,
because cancelling with a `DS` at the registry can SERVFAIL the whole zone), and the escalation
(Cloudflare support ticket with the TLD, the RDAP result, and the `DS`). Step 3 now shows the RDAP
command beside the DoH checks and says how to read it. The 575-002 `arch.timewarp.work` runbook
(`kanban/done/575-002-…/runbook-dns-aid.md`) gets the same content as numbered steps in step 1
("If it stays pending", using `https://rdap.nic.work/domain/timewarp.work`), replacing its
"more than a day" advice, plus the RDAP line in step 3. Docs only; no code change.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (includes `check-client-names`).
- `./bin/dev lint-skills`: 17 skills linted, 17 passed; skill specs lint clean.
- No test files touched or covering this change (Markdown only).

### How to validate

- Smoke: read `skills/tw-deploy/references/dns-aid-and-dnssec.md` step 1 and step 3, and
  `runbook-dns-aid.md` step 1 "If it stays pending" and step 3.
- Expect: each names the `pending` + `delegationSigned: false` detection with the RDAP command,
  the about-an-hour Cancel Setup / re-enable remedy, the cancel-only-while-unsigned safety rule,
  and the support-ticket escalation (TLD, RDAP result, `DS`).
- Smoke: `curl -sL https://rdap.org/domain/timewarp.work | jq '.secureDNS'`.
- Expect: an object with `"delegationSigned": true` (the command shape the docs show works).
- Smoke: `./bin/dev lint-skills`. Expect: all skills pass.

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ee71df57-448f-459c-9880-44f76f3f093f, max-turns 500, Done — 2026-12-09T09:40:15Z
