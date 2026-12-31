# Add Resend and SMTP as optional mail adapters

Lands-with: 726

## Description

Add `TimeWarp.Mail.Resend` and `TimeWarp.Mail.Smtp` as packable libraries the template host does not reference. Resend is the reference HTTP adapter. SMTP is the MIME proof and is not an unrestricted sender. The binding resolution is Decision 1 and Decision 5 of task 726. Locate `rfc/rfc.md` with `find kanban -type f -path '*/726-rfc-production-email/rfc/rfc.md'` (exactly one match).

Postmark, Amazon SES, Mailgun, Azure Communication Services, and Microsoft 365 Graph `sendMail` are not this task. Graph, if a later task adds it, is the only package that may reference Graph or Entra.

## Checklist

- [ ] `TimeWarp.Mail.Resend` sends with a typed `HttpClient` to `POST /emails` (or batch). No vendor SDK. It does not call Resend Broadcasts
- [ ] One `Idempotency-Key` per logical send, frozen body, kept by Resend for 24 hours. Retry a timeout or a 5xx only with that key. Do not retry `409 invalid_idempotent_request`. A later retry is allowed for `409 concurrent_idempotent_requests`. `429` backs off and is not treated as a 5xx
- [ ] The named client may keep the standard resilience handler's timeout and circuit breaker. It must not add a POST retry beside the idempotent one. `DisableForUnsafeHttpMethods` already skips POST on the app-wide handler; do not describe this client as free of `ConfigureHttpClientDefaults` unless the registration removes those handlers
- [ ] Verify Resend webhooks from the raw body with `svix-id`, `svix-timestamp`, and `svix-signature`, then call the suppression and opt-out ports. The core library does not verify Svix
- [ ] `TimeWarp.Mail.Smtp` uses MailKit inside that package only. One attempt, no idempotency key. The SMTP module refuses `Mail:Delivery` `Unrestricted` until a bounce intake is registered. This task does not add that intake
- [ ] A transport that cannot preserve `In-Reply-To`, `References`, or a custom header the caller set fails the send. It does not drop the header
- [ ] `FromAddress` and `FromDisplayName` reject CR and LF. Credentials are configuration or `IProtectedSecretStore` names. `MailOptions` grows no Resend or SMTP fields; those sections live in the adapter assemblies
- [ ] Neither package is a `ProjectReference` of `web-server`, `web-application`, or `web-spa`. Adding one is a reference plus a module registration that replaces `IEmailSender` after `MailModule`
- [ ] The development sender and `SmokeNoPostgres` still build with neither package referenced

## Notes

A live adapter without the fence can mail the world. This task starts after the fence and the durable-store startup check exist.

## Depends on

726-002, which depends on 726-001.
