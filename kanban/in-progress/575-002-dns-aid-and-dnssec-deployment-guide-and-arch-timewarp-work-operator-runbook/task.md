# DNS-AID and DNSSEC deployment guide and arch timewarp work operator runbook

## Description

Document DNS for AI Discovery (DNS-AID) and DNSSEC setup in `skills/tw-deploy/` for every `timewarp-architecture` deployment, and produce an exact operator runbook for applying the DNS records and DNSSEC to `arch.timewarp.work` on `timewarp.work` (preserving grey-cloud DNS-only). Together with `575-001`, this takes `isitagentready.com/arch.timewarp.work` to **100/100**.

## Propagation

likely

## Parent

575

## Requirements

1. **Reusable deployment skill reference (`skills/tw-deploy/`):**
   - Add a reference doc (e.g., `skills/tw-deploy/references/dns-aid-and-dnssec.md`) and link it from `skills/tw-deploy/SKILL.md`.
   - Cover:
     - Enabling DNSSEC on Cloudflare DNS and publishing the `DS` record at the domain registrar (explicitly noting that DNSSEC works with grey-cloud DNS-only records and does not require Cloudflare orange-cloud proxying).
     - Publishing ServiceMode `SVCB` (and/or `HTTPS`) records under `_agents.<host>` per IETF DNS-AID / RFC 9460:
       - `_index._agents.<host>` (`SVCB 1 <host>. alpn="h2,http/1.1" port=443 mandatory=alpn,port`)
       - `_a2a._agents.<host>` (`SVCB 1 <host>. alpn="a2a" port=443 mandatory=alpn,port`, when publishing A2A)
       - `_mcp._agents.<host>` (only when a live Streamable-HTTP `/mcp` endpoint ships; omit for stubs)
     - Optional ARD DNS records (`TXT _catalog._agents.<host>` containing `url=https://<host>/.well-known/ai-catalog.json`).
     - Verification commands using DNS-over-HTTPS (`https://cloudflare-dns.com/dns-query?name=...&type=SVCB` and `type=DS`, verifying `Status: 0`, `AD: true`, and returned `SVCB` answers) and `POST https://isitagentready.com/api/scan`.
2. **Concrete `arch.timewarp.work` operator runbook:**
   - Add `runbook-dns-aid.md` inside this task folder with copy-paste Cloudflare DNS record values and DoH verification commands specifically for `arch.timewarp.work` / `timewarp.work`.
   - Reiterate the grey-cloud invariant from `kanban/done/112-stand-up-shared-timewarpwork-ingress-chain-to-wsl-for-exposing-local-apps/runbook-public-path.md` (do not orange-cloud `*.timewarp.work`).
   - Omit `_mcp._agents.arch.timewarp.work` until `575-006` ships live MCP tools.
3. **Validation:**
   - `./bin/dev lint-skills` passes (vally lint on `skills/tw-deploy/`).
   - `ganda repo audit` passes.

## Goal (implementer restatement)

Give every generated app's operator one place in `tw-deploy` that says how to make its public
host discoverable through DNS: turn on DNSSEC (zone signing plus the DS record at the registrar,
which works on grey-cloud DNS-only records), and publish the DNS-AID ServiceMode `SVCB` records
under `_agents.<host>` (`_index`, `_a2a`, and `_mcp` only once a live MCP endpoint ships), plus
the optional ARD `TXT` pointer. Then write a copy-paste runbook for `arch.timewarp.work` on the
`timewarp.work` zone that applies exactly those records with the `cf` CLI, keeps the grey-cloud
invariant, leaves `_mcp` out until 575-006, and verifies with DoH and the isitagentready scan.

Acceptance:

- `skills/tw-deploy/references/dns-aid-and-dnssec.md` exists, is linked from `SKILL.md`, and
  covers DNSSEC enable + DS, the three `SVCB` names with their values, the ARD `TXT`, `cf` CLI
  commands, and DoH + scanner verification.
- `runbook-dns-aid.md` in this task folder has the exact `arch.timewarp.work` commands and
  expected results, the grey-cloud warning, and no `_mcp` record.
- `./bin/dev lint-skills` and `./bin/dev build` pass (the host audit step runs `ganda repo audit`).
- No product code change: the runbook is applied by the operator after merge (tracked on 575).

## Checklist

- [x] Add `skills/tw-deploy/references/dns-aid-and-dnssec.md` and link from `skills/tw-deploy/SKILL.md`
- [x] Write `runbook-dns-aid.md` for `arch.timewarp.work` / `timewarp.work`
- [x] Run `./bin/dev lint-skills`, `./bin/dev build`, and `ganda repo audit` (audit is the walk's host audit step)

## Review

- Round 1: Done

## Notes

- Cloudflare CLI (`cf`, v1.0.0-rc.9) is installed and authenticated via API token on this host (`cf auth whoami`; discover commands with `cf cli search "<task>"` and `cf schema ...`, keeping search queries anonymous without domains/emails/IDs). Include verified `cf` CLI commands in `skills/tw-deploy/references/dns-aid-and-dnssec.md` and `runbook-dns-aid.md` for enabling DNSSEC and managing `_agents` `SVCB`/`HTTPS`/`TXT` records (keeping `*.timewarp.work` grey-cloud DNS-only), alongside DoH verification commands.
- Post-merge operator step (tracked on parent `575`): operator applies DNSSEC + SVCB records on `timewarp.work` using `runbook-dns-aid.md` (via `cf` CLI / registrar DS record if needed) and verifies `AD: true` and `checks.discoverability.dnsAid.status == "pass"`.
- Baseline DoH check on `2026-12-07`: `timewarp.work` is hosted on Cloudflare DNS (`bella.ns.cloudflare.com`), `arch.timewarp.work` resolves to `49.0.91.107` (DNS-only), `DS` query returns no answer (`AD: false`), and `_index._agents` / `_a2a._agents` / `_mcp._agents` return empty `NOERROR`.
- Scanner checks `SVCB` and `HTTPS` at `_index._agents.<host>`, `_a2a._agents.<host>`, `_mcp._agents.<host>`, and `TXT` at `_index._agents.<host>` via Cloudflare DoH (`https://cloudflare-dns.com/dns-query`).

## Results

Adds `skills/tw-deploy/references/dns-aid-and-dnssec.md`, the operator guide for making a deployed
app's public host discoverable through DNS: enable DNSSEC on Cloudflare DNS (`cf dns dnssec edit
--status active`, `DS` at the registrar, automatic under Cloudflare Registrar), publish the DNS-AID
ServiceMode `SVCB` records `_index._agents.<host>` and `_a2a._agents.<host>` (and `_mcp` only once
a live Streamable-HTTP endpoint ships), the optional ARD `TXT` at `_catalog._agents.<host>`, and
verify with Cloudflare DoH (`Status 0`, `AD true`) and the isitagentready scan. It states that all
of this works on grey-cloud DNS-only records, and warns that a host answered only by a wildcard
needs its own address record first: the `_agents` records make the host an empty non-terminal, and
under RFC 4592 a wildcard does not answer one. `skills/tw-deploy/SKILL.md` links the guide from
its operator steps and adds DNS triggers to `when-to-use`; one wrapped line was joined to keep the
file under vally's 500-line limit. The task folder adds `runbook-dns-aid.md`, the copy-paste
runbook for `arch.timewarp.work` on `timewarp.work`. It was checked against the live zone on
2026-12-09: Cloudflare Registrar, DNSSEC disabled, and `arch` answered by `*.timewarp.work` →
`49.0.91.107` grey cloud, so the runbook pins an explicit grey-cloud `A` record first. It omits
`_mcp` until 575-006 and repeats the grey-cloud invariant from task 112. Nothing was applied to
the zone; the operator applies the runbook after merge (tracked on parent 575). `cf` commands were
checked with `--help`, `--dry-run`, and read-only `get`/`list` calls only.

Gates:

- `./bin/dev lint-skills`: PASS, 17 skills linted, 17 passed (the first run failed on tw-deploy
  `SKILL.md` at 507 lines > 500; fixed and rerun). Needed `npm install -g @microsoft/vally-cli@0.19.0`
  on this host first, as the verb's error says.
- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- Tests: no test file was added or edited, and no production code changed (markdown only), so no
  test file was run.
- `ganda repo audit`: left to the walk's host audit step.

### How to validate

Smoke:

- `./bin/dev lint-skills`
- Read `skills/tw-deploy/references/dns-aid-and-dnssec.md` and the new bullet in
  `skills/tw-deploy/SKILL.md` (Operator steps, after "Without the `dev` CLI").
- Read `kanban/in-progress/575-002-…/runbook-dns-aid.md`. Its step 0 commands are read-only and
  can be run as-is with an authenticated `cf`.

Expect:

- tw-deploy passes vally lint (2/2 checks), and `SKILL.md` is at most 500 lines.
- The guide covers DNSSEC enable + `DS`, the `_index` / `_a2a` / `_mcp` `SVCB` values, the ARD
  `TXT`, the wildcard caveat, `cf` commands, DoH checks, and the scanner check.
- The runbook has no `_mcp._agents.arch.timewarp.work` record, never sets `proxied` true, and
  ends with DoH and scan expectations (`AD true`, `dnsAid.status` `pass`).

### Review

Round 1, effort 2, roster general (one reviewer). Counts: bug 0 open / 0 fixed / 0 wontfix, suggestion 0, nit 0. Final open count 0. Disposition: clean (`review/disposition.md`). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. The restatement matches the original task, so `## Learnings` has no misread. No screenshots were listed. Build, test, and audit were not re-run here; `./bin/dev lint-skills` and `./bin/dev build` stay the implementer's recorded results, and `ganda repo audit` stays on the host audit node.

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session b7cd132b-37aa-4b0c-9cc9-0eff7810e215, max-turns 500, Done — 2026-12-08T17:14:12Z
- Review oracle round 1: review by reviewer-grok (grok, vendor xai, model grok-4.7), session 01a256a6-190d-7a71-b40d-204a76c5ca7a, effort 2, roster general, turn cap 120, Done with 0 open findings, disposition clean — 2026-12-09
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a256a6-190d-7a71-b40d-204a76c5ca7a, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-08T17:20:26Z
