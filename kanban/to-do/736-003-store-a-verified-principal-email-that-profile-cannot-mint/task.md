# Store a verified principal email that profile cannot mint

Lands-with: 736

## Description

Add the only production caller of `VerifiedPrincipalEmail.VerificationBoundary.Issue`. A profile address the user typed is not that caller. Until this store exists, `InboundReplyTrust` full-pass dispositions stay unreachable in production. `Issue` is internal to the web application assembly and the credential constructor is private. This store is compiled into that assembly. Do not make `Issue` public.

The binding resolution is task 736, Decision 3. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open it.

## Checklist

- [ ] Persist a verification ceremony (principal id, address, timestamp, ceremony id). Call `VerifiedPrincipalEmail.VerificationBoundary.Issue` only after that ceremony succeeds. Do not add a public constructor that takes an address and a timestamp. The credential carries the same `PrincipalId` as the ceremony
- [ ] `Profile.SetEmail` does not call `Issue` and gains no verified-at field. Directory sync that calls `SetEmail` is not verification
- [ ] The ceremony is an in-app confirmation of the address. A matching `From:` header is not the ceremony
- [ ] Inbound trust reads this store. It does not compare `Profile.Email`
- [ ] `SmokeNoPostgres` keeps an in-memory ceremony list that dies with the process. Durable rows sit behind the existing `#if postgres` gate

## Notes

`BrowserConfirmation` from `InboundReplyTrust` is an in-app step for the principal on the reply-token row. It is not mail sent to the header `From`, and it does not by itself mark the address verified.
