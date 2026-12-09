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

## Checklist

- [ ] Guide updated (`skills/tw-deploy/references/dns-aid-and-dnssec.md`)
- [ ] Stall detection, remedy, safety rule and escalation in the runbook steps
- [ ] `dev lint-skills`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-09)
