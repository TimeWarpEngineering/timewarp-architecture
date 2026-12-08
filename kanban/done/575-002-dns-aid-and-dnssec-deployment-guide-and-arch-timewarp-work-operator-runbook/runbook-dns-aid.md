# Runbook: DNS-AID and DNSSEC for arch.timewarp.work

Applies DNSSEC on the `timewarp.work` zone and the DNS-AID records for `arch.timewarp.work`.
The general guide is `skills/tw-deploy/references/dns-aid-and-dnssec.md`. This file is the exact
copy-paste for this host. Run it from any shell where `cf auth whoami` succeeds (API token with
DNS edit and DNSSEC edit on the zone).

## Facts this runbook relies on

Checked 2026-12-09:

| Fact | Value | How checked |
|------|-------|-------------|
| Zone | `timewarp.work`, Cloudflare DNS (`bella.ns.cloudflare.com`) | DoH SOA in the authority section |
| Registrar | Cloudflare, Inc. (Cloudflare Registrar) | RDAP `https://rdap.nic.work/domain/timewarp.work` |
| Delegation | unsigned (`secureDNS.delegationSigned: false`, no `DS`) | RDAP, DoH `type=DS` |
| Zone DNSSEC | `"status": "disabled"` | `cf dns dnssec get -z timewarp.work` |
| `arch.timewarp.work` | `A 49.0.91.107`, DNS only (grey cloud), answered by the wildcard `*.timewarp.work`; no record of its own | DoH `type=A`, `cf dns records list --type A` |
| `_agents` records | none (`_index`, `_a2a`, `_mcp` return empty NOERROR) | DoH `type=SVCB` |

Because the registrar is Cloudflare Registrar, enabling DNSSEC on the zone also publishes the
`DS` at the `.work` registry. There is no registrar form to fill in.

## Grey cloud invariant

`*.timewarp.work` stays **grey cloud** (DNS only). Proxied mode inserts Cloudflare TLS
termination and advertises ECH, both of which break the Phase-2 SNI split
(`kanban/done/112-stand-up-shared-timewarpwork-ingress-chain-to-wsl-for-exposing-local-apps/runbook-public-path.md`).
The wildcard `*.timewarp.work` and every other existing record stay as they are. The one new
address record (step 0) is created with `"proxied":false`. DNSSEC signs DNS-only records; `SVCB`
and `TXT` records cannot be proxied. If any step offers a "proxied" toggle, leave it off.

## 0. Before, and pin arch to its own A record

```bash
cf auth whoami
cf dns dnssec get -z timewarp.work 2>/dev/null | jq '{status}'     # {"status":"disabled"}
cf dns records list -z timewarp.work --type A 2>/dev/null | jq -c '.[] | {name, content, proxied}'
# expect *.timewarp.work → 49.0.91.107, proxied false; no arch.timewarp.work row
cf dns records list -z timewarp.work --name-endswith "_agents.arch.timewarp.work" 2>/dev/null | jq 'length'   # 0
```

`arch.timewarp.work` has no record of its own; the wildcard answers it. Creating
`_index._agents.arch.timewarp.work` makes `arch.timewarp.work` an empty non-terminal, and under
RFC 4592 a wildcard does not answer an empty non-terminal. Cloudflare's advanced (Foundation DNS)
nameservers follow that rule; the standard ones currently do not, but the runbook should not
depend on it. Give `arch` its own grey-cloud `A` record with the same address first:

```bash
cf dns records create -z timewarp.work --body '{"type":"A","name":"arch.timewarp.work","content":"49.0.91.107",
  "ttl":300,"proxied":false,"comment":"explicit so _agents.arch records do not shadow the wildcard (575-002)"}'
```

If the step 0 list shows `_agents` records already, use `cf dns records edit -z timewarp.work
<record-id> --body '…'` with the same body as step 2 instead of `create`.

## 1. DNSSEC

```bash
cf dns dnssec edit -z timewarp.work --status active
cf dns dnssec get  -z timewarp.work | jq '{status, ds, key_tag, algorithm, digest_type}'
# status "pending" until the registry has the DS, then "active"; algorithm "13", digest_type "2"
```

If the status stays `pending` for more than a day, open the Cloudflare dashboard → Domain
Registration → `timewarp.work` → DNSSEC and confirm the `DS` shows there.

## 2. DNS-AID records

No `_mcp._agents.arch.timewarp.work` record: `/.well-known/mcp/server-card.json` is a stub until
task 575-006 ships live MCP tools. Add it in that task.

```bash
cf dns records create -z timewarp.work --body '{"type":"SVCB","name":"_index._agents.arch.timewarp.work","ttl":1,
  "data":{"priority":1,"target":"arch.timewarp.work.","value":"alpn=\"h2,http/1.1\" port=443 mandatory=alpn,port"},
  "comment":"DNS-AID index (575-002)"}'

cf dns records create -z timewarp.work --body '{"type":"SVCB","name":"_a2a._agents.arch.timewarp.work","ttl":1,
  "data":{"priority":1,"target":"arch.timewarp.work.","value":"alpn=\"a2a\" port=443 mandatory=alpn,port"},
  "comment":"DNS-AID A2A agent card (575-002)"}'

cf dns records create -z timewarp.work --body '{"type":"TXT","name":"_catalog._agents.arch.timewarp.work","ttl":1,
  "content":"\"url=https://arch.timewarp.work/.well-known/ai-catalog.json\"",
  "comment":"ARD catalog pointer (575-002)"}'

cf dns records list -z timewarp.work --name-endswith "_agents.arch.timewarp.work" 2>/dev/null \
  | jq '.[] | {name, type, data, content}'
# three records: two SVCB, one TXT
```

The same values for the dashboard (DNS → Records → Add record):

| Type | Name | Priority | Target | Value / Content | TTL |
|------|------|----------|--------|-----------------|-----|
| SVCB | `_index._agents.arch` | 1 | `arch.timewarp.work.` | `alpn="h2,http/1.1" port=443 mandatory=alpn,port` | Auto |
| SVCB | `_a2a._agents.arch` | 1 | `arch.timewarp.work.` | `alpn="a2a" port=443 mandatory=alpn,port` | Auto |
| TXT | `_catalog._agents.arch` | — | — | `url=https://arch.timewarp.work/.well-known/ai-catalog.json` | Auto |

## 3. Verify

```bash
doh() { curl -s -H 'accept: application/dns-json' \
  "https://cloudflare-dns.com/dns-query?name=$1&type=$2&do=1" | jq -c '{Status, AD, Answer}'; }

doh timewarp.work DS                                # Status 0, AD true, one type 43 answer
doh _index._agents.arch.timewarp.work SVCB          # Status 0, AD true, "1 arch.timewarp.work. … alpn=h2,http/1.1 …"
doh _a2a._agents.arch.timewarp.work SVCB            # Status 0, AD true, "1 arch.timewarp.work. … alpn=a2a …"
doh _catalog._agents.arch.timewarp.work TXT         # Status 0, AD true, url=https://arch.timewarp.work/.well-known/ai-catalog.json
doh _mcp._agents.arch.timewarp.work SVCB            # Status 0, no Answer (intended until 575-006)
doh arch.timewarp.work A                            # Status 0, AD true, 49.0.91.107 (still DNS only)
```

`AD` `false` with an answer present means DNSSEC is still `pending` (step 1). An empty answer
right after creating a record is the 1800 s negative-cache TTL from the earlier empty lookups;
wait and query again.

Then the scanner:

```bash
curl -s -X POST https://isitagentready.com/api/scan -H 'content-type: application/json' \
  -d '{"url":"https://arch.timewarp.work"}' \
  | jq '.checks.discoverability.dnsAid | {status, details: (.details | {dnssecValidated, serviceRecordCount, records})}'
# expect: status "pass", dnssecValidated true, serviceRecordCount 2
```

Record the DoH output and the scan result on parent task 575.

## Roll back

```bash
cf dns records list -z timewarp.work --name-endswith "_agents.arch.timewarp.work" 2>/dev/null | jq -r '.[].id' \
  | xargs -r -n1 cf dns records delete -z timewarp.work
```

The explicit `arch.timewarp.work` `A` record can stay; it gives the same answer as the wildcard.

Turning DNSSEC off is a two-step: with Cloudflare Registrar, `cf dns dnssec edit -z timewarp.work
--status disabled` removes the `DS` first. Do not disable signing while a `DS` is still at the
registry under another registrar; validating resolvers would then return SERVFAIL for the whole
zone.
