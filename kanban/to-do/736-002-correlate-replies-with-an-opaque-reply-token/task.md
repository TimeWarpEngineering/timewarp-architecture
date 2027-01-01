# Correlate replies with an opaque reply token

Lands-with: 736

## Description

Mint the reply address task 736 resolved and correlate an inbound delivery back to the stored row. The local-part is an unguessable id. It is not an HMAC payload.

The binding resolution is task 736, Decision 2. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open it.

## Depends on

736-001 for the inbox row this id points at. When `EmailMessage` gains `ReplyTo` (task 726-001), outbound mail writes this local-part. Until that property exists, the issuer is callable without it.

## Checklist

- [ ] Mint a 128-bit id from a CSPRNG. Encode it in base32 with no dots. The local-part is `reply+` plus that id, at most 64 octets, or the mint fails
- [ ] Compare the id case-insensitively. Store purpose, correlation id, the outbound recipient's `PrincipalId`, `InboundReplyTrust.RecipientHash` of the outbound addr-spec (64 lowercase hex characters), expiry, consumption, and the outbound `Message-Id` on the row. Do not put those fields in the address. `Decide` treats a matching address with a different principal as unbound, and it treats a different verified address of the same principal as unbound when that stored hash does not equal `RecipientHash` of the aligned `From`. Pass that stored hash into `Decide` on every authentic token, not only when the local-part was rewritten. Do not pass the addr-spec where the hash belongs
- [ ] An unknown id is `Invalid`. Scanned mail with no id is `Absent`, not a failure
- [ ] `NamedAction` consumption is unique in the same commit as the effect. A second delivery is not a second action
- [ ] Every authentic token path checks the stored recipient hash against `RecipientHash` of the aligned `From`, including when the local-part still contains the id. A verified address of the same principal does not bind the token when its hash differs. The raw addr-spec is not a match. `In-Reply-To` and `References` select the row only together with the id, or, when the local-part was rewritten, only when that same recipient hash matches and the stored `PrincipalId` equals the verified principal. They never authorize alone
- [ ] Do not stamp `HttpContext.User`. Do not take `IProtectedSecretStore`. The executor calls the command's existing policy as an explicit principal argument

## Notes

`ThreadText` ids are reusable until expiry. Each inbound `Message-Id` is still single-use in the inbox from 736-001. The purpose field is the action binding Decision 4 calls the action id stored with the token. Arguments are not stored on the row and are not put in the address.
