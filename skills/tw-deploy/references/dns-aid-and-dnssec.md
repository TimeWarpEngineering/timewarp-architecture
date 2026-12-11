# DNS-AID and DNSSEC for a deployed host

An app's public host (`<host>`, for example `app.example.com` in the zone `<zone>`,
`example.com`) can tell agents where its discovery surfaces are through DNS. That is DNS for AI
Discovery (DNS-AID): ServiceMode `SVCB` records (RFC 9460) under `_agents.<host>`. Agents trust
those answers only when the zone is signed, so DNS-AID goes with DNSSEC. The app serves the HTTP
side already (`/.well-known/ai-catalog.json`, `/.well-known/agent-card.json`, the RFC 8288 `Link`
header); nothing here changes the app or the AppHost. It is zone data the operator applies once
per public host, after the first deploy gives the host an address.

The commands use the Cloudflare CLI (`cf`) because Cloudflare DNS is the org's DNS host. Any DNS
host that signs zones and serves `SVCB` works the same way; only the commands change.

## Grey cloud stays grey

DNSSEC and DNS-AID do **not** need Cloudflare proxying. Cloudflare signs every record in a
DNSSEC-enabled zone, DNS-only (grey cloud) records included, and `SVCB` and `TXT` records cannot
be proxied at all. Do not switch the host's `A`/`AAAA`/`CNAME` record to Proxied (orange cloud) as
part of this work. Proxying changes TLS termination and advertises ECH, which breaks an ingress
that routes by SNI. Leave `proxied` as it is.

## 1. Turn on DNSSEC

```bash
cf dns dnssec get  -z <zone>                    # "status": "disabled" before
cf dns dnssec edit -z <zone> --status active    # Cloudflare starts signing the zone
cf dns dnssec get  -z <zone>                    # "status": "pending" until the parent has the DS
```

`cf dns dnssec get` returns the `DS` record the parent zone needs (`ds`, plus `key_tag`,
`algorithm` 13, `digest_type` 2, and `digest`).

- **Registrar is Cloudflare Registrar:** Cloudflare is meant to publish the `DS` at the registry
  by itself, usually within minutes. The push can stall; see below.
- **Any other registrar:** paste the `DS` fields into the registrar's DNSSEC page (key tag,
  algorithm 13 / ECDSAP256SHA256, digest type 2 / SHA-256, digest).

Find the registrar with RDAP (the `registrar` entity): `curl -sL https://rdap.org/domain/<zone>`.
The zone's status becomes `active` once Cloudflare sees the `DS` at the parent. Registries and
resolver caches can take a while; the parent's `DS` TTL bounds it.

### When the Cloudflare Registrar DS push stalls

Two signs together mean the automatic push stalled: `cf dns dnssec get` still says `pending`
(the dashboard says "DNSSEC is pending while we automatically add the DS record on your domain"),
and the registry has no `DS`:

```bash
cf dns dnssec get -z <zone> | jq '{status, ds}'                 # "pending"
curl -sL https://rdap.org/domain/<zone> | jq '.secureDNS'       # "delegationSigned": false
```

RDAP reads the registry itself, so it does not wait on a resolver cache. The same check sits with
the DoH checks in step 3.

**Remedy.** If the status is still `pending` after about an hour and RDAP still shows
`delegationSigned` `false`, cancel and re-enable. Do not wait a day: on `timewarp.work`
(2026-12-08) the push sat `pending` for about nine hours, and a re-enable put the `DS` at the
registry within minutes.

- Dashboard: the zone → DNS → Settings → DNSSEC → **Cancel Setup**, then **Enable DNSSEC**.
- `cf dns dnssec get` after the re-enable shows the new `DS` (the key tag can change).

**Safety rule.** Cancel only while RDAP shows `delegationSigned` `false`. On Cloudflare Registrar,
cancelling does not stop signing: the zone keeps serving its signatures while Cloudflare withdraws
the `DS`. The danger is the re-enable. It can sign with a new key tag, and while the registry
still holds the old `DS`, validating resolvers can return SERVFAIL for the whole zone. With a
`DS` present, wait until `cf dns dnssec get` shows `active`; do not cancel. A resolver can still
answer without `AD` for up to the parent's `DS` TTL after the registry has the `DS`.

**Escalation.** If the re-enable also stays `pending` for about an hour with `delegationSigned`
`false`, open a Cloudflare support ticket. Include the TLD, the RDAP `secureDNS` output, and the
`DS` from `cf dns dnssec get`.

## 2. Publish the DNS-AID records

| Name | Type | Value | When |
|------|------|-------|------|
| `_index._agents.<host>` | `SVCB` | `1 <host>. alpn="h2,http/1.1" port=443 mandatory=alpn,port` | always |
| `_a2a._agents.<host>` | `SVCB` | `1 <host>. alpn="a2a" port=443 mandatory=alpn,port` | the app serves `/.well-known/agent-card.json` (every generated app does) |
| `_mcp._agents.<host>` | `SVCB` | `1 <host>. alpn="mcp" port=443 mandatory=alpn,port` | the app serves the live Streamable-HTTP server at `POST /mcp` and its card `/.well-known/mcp/server-card.json` has `capabilities.tools` `true` (every generated app does). Check the card before publishing on an app that removed it |
| `_catalog._agents.<host>` | `TXT` | `url=https://<host>/.well-known/ai-catalog.json` | optional ARD pointer to the catalog |

Priority `1` is ServiceMode (priority `0` is AliasMode and carries no parameters). The target is
the host itself with a trailing dot. An `HTTPS` record with the same value is also accepted by
scanners; publish `SVCB` only, not both.

**A host answered only by a wildcard needs its own record first.** When `<host>` resolves through
`*.<zone>` and has no record of its own, creating `_index._agents.<host>` turns `<host>` into an
empty non-terminal. Under RFC 4592 a wildcard does not answer an empty non-terminal, so the host
can stop resolving (Cloudflare's advanced nameservers apply that rule). Before step 2, create an
explicit `A`/`AAAA` (or `CNAME`) for `<host>` with the wildcard's value and the same proxy status.

Cloudflare's API takes the `SVCB` value as `data.priority`, `data.target`, and `data.value` (the
parameter list). `ttl` `1` is "auto". Add `--dry-run` first to see the request.

```bash
cf dns records create -z <zone> --body '{"type":"SVCB","name":"_index._agents.<host>","ttl":1,
  "data":{"priority":1,"target":"<host>.","value":"alpn=\"h2,http/1.1\" port=443 mandatory=alpn,port"}}'

cf dns records create -z <zone> --body '{"type":"SVCB","name":"_a2a._agents.<host>","ttl":1,
  "data":{"priority":1,"target":"<host>.","value":"alpn=\"a2a\" port=443 mandatory=alpn,port"}}'

cf dns records create -z <zone> --body '{"type":"SVCB","name":"_mcp._agents.<host>","ttl":1,
  "data":{"priority":1,"target":"<host>.","value":"alpn=\"mcp\" port=443 mandatory=alpn,port"}}'

cf dns records create -z <zone> --body '{"type":"TXT","name":"_catalog._agents.<host>","ttl":1,
  "content":"\"url=https://<host>/.well-known/ai-catalog.json\""}'

cf dns records list -z <zone> --name-endswith "_agents.<host>" 2>/dev/null | jq '.[] | {id, name, type, data, content}'
```

`cf dns records create` adds a record even when one with the same name and type exists. Run
`list` first, and change an existing record with `cf dns records edit -z <zone> <record-id>
--body '…'` instead of adding a second one.

## 3. Verify

Query Cloudflare's DNS-over-HTTPS resolver the way agent-readiness scanners do (`do=1` asks for
DNSSEC data). `Status` `0` is NOERROR. `AD` `true` means the answer validated through the chain
from the root.

```bash
doh() { curl -s -H 'accept: application/dns-json' \
  "https://cloudflare-dns.com/dns-query?name=$1&type=$2&do=1" | jq -c '{Status, AD, Answer}'; }

doh <zone> DS                          # Status 0, AD true, Answer has a type 43 entry
doh _index._agents.<host> SVCB         # Status 0, AD true, Answer has a type 64 entry for <host>.
doh _a2a._agents.<host> SVCB           # Status 0, AD true, Answer has a type 64 entry, alpn=a2a
doh _mcp._agents.<host> SVCB           # Status 0, AD true, Answer has a type 64 entry, alpn=mcp
doh _catalog._agents.<host> TXT        # Status 0, AD true, url=https://<host>/.well-known/ai-catalog.json
doh <host> A                           # unchanged address (still DNS only, not a Cloudflare IP)
curl -sS https://<host>/.well-known/mcp/server-card.json | jq '.capabilities.tools'   # true before _mcp is published

curl -sL https://rdap.org/domain/<zone> | jq '.secureDNS'   # registry view: "delegationSigned": true
```

When `doh <zone> DS` has no answer, RDAP tells a registry without a `DS` (`delegationSigned`
`false`: the push stalled, see step 1) from a resolver that has not caught up yet (`true`).

The `SVCB` answer `data` is presentation format with the quotes removed, for example
`1 <host>. mandatory=alpn,port alpn=h2,http/1.1 port=443`. Match on the target and the `alpn`
value, not the exact string. An `AD` of `false` with an answer present means DNSSEC is not active
yet (step 1 still `pending`; check RDAP for a stalled push). An empty answer with `Status` `0` means the record is missing or not
yet visible past the negative-cache TTL.

Then scan:

```bash
curl -s -X POST https://isitagentready.com/api/scan -H 'content-type: application/json' \
  -d '{"url":"https://<host>"}' | jq '.checks.discoverability.dnsAid | {status, details: (.details | {dnssecValidated, serviceRecordCount, records})}'
```

`status` `pass` with `dnssecValidated` `true` is the goal. The scanner queries `SVCB` and `HTTPS`
at `_index`, `_a2a`, and `_mcp` under `_agents.<host>`, plus `TXT` at `_index._agents.<host>`.
