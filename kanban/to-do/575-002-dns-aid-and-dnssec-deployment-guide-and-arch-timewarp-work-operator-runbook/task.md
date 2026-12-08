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

## Checklist

- [ ] Add `skills/tw-deploy/references/dns-aid-and-dnssec.md` and link from `skills/tw-deploy/SKILL.md`
- [ ] Write `runbook-dns-aid.md` for `arch.timewarp.work` / `timewarp.work`
- [ ] Run `./bin/dev lint-skills`, `./bin/dev build`, and `ganda repo audit`

## Notes

- Cloudflare CLI (`cf`, v1.0.0-rc.9) is installed and authenticated via API token on this host (`cf auth whoami`; discover commands with `cf cli search "<task>"` and `cf schema ...`, keeping search queries anonymous without domains/emails/IDs). Include verified `cf` CLI commands in `skills/tw-deploy/references/dns-aid-and-dnssec.md` and `runbook-dns-aid.md` for enabling DNSSEC and managing `_agents` `SVCB`/`HTTPS`/`TXT` records (keeping `*.timewarp.work` grey-cloud DNS-only), alongside DoH verification commands.
- Post-merge operator step (tracked on parent `575`): operator applies DNSSEC + SVCB records on `timewarp.work` using `runbook-dns-aid.md` (via `cf` CLI / registrar DS record if needed) and verifies `AD: true` and `checks.discoverability.dnsAid.status == "pass"`.
- Baseline DoH check on `2026-12-07`: `timewarp.work` is hosted on Cloudflare DNS (`bella.ns.cloudflare.com`), `arch.timewarp.work` resolves to `49.0.91.107` (DNS-only), `DS` query returns no answer (`AD: false`), and `_index._agents` / `_a2a._agents` / `_mcp._agents` return empty `NOERROR`.
- Scanner checks `SVCB` and `HTTPS` at `_index._agents.<host>`, `_a2a._agents.<host>`, `_mcp._agents.<host>`, and `TXT` at `_index._agents.<host>` via Cloudflare DoH (`https://cloudflare-dns.com/dns-query`).

## Session

- Created: 635345 (2026-12-06)
