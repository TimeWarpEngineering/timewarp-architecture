# Add the Resend inbound webhook adapter

Lands-with: 736

## Description

Add the first HTTP inbound adapter. It is Resend receiving: a Svix-signed `email.received` webhook, then a retrieve call for the body and the server-computed `authentication` object. The package is optional. `web-server` does not reference it.

The binding resolution is task 736, Decision 1. Locate `rfc/rfc.md` with `find kanban -type f -path '*/736-rfc-inbound-email-async-human-agent-reply-loop/rfc/rfc.md'` (exactly one match). Do not re-open it. SES, Postmark, Mailgun, Cloudflare, and Azure Communication Services stay unbuilt.

## Depends on

736-001 for the inbox row and the ack-after-commit rule.

## Checklist

- [x] Add `TimeWarp.Mail.Inbound.Resend` as a packable project the template host does not reference. Typed `HttpClient` only. No Resend NuGet package, no AWS SDK, no Graph
- [x] Verify `svix-id`, `svix-timestamp`, and `svix-signature` over the raw body. A bad signature is `401` or `400` and writes no row
- [x] Commit a `RetrievePending` job for `(provider id, svix-id)` before `200`. The job is durable work, not a finished message. Restart retries an unfinished GET without another webhook. A repeat POST of the same id returns `200`, does not insert a second job, and does not depend on that POST to make progress
- [x] Read SPF, DKIM, and DMARC from the retrieve `authentication` object only. Do not search MIME `Authentication-Results`. Map `null`, `unknown`, and `processing_failed` to `Unavailable` for both DKIM and DMARC. `InboundReplyTrust` attributes only when aligned DKIM is `pass` and DMARC is `pass`. DMARC `gray`, `fail`, and `missing` are not pass. SPF-only DMARC is not pass
- [x] Parse the reply id from the address the provider accepted, not from header `To` and not from `received_for`
- [x] Exclude the project directory in the existing `(true)` template modifier. Do not add a symbol

## Notes

Resend receiving on a domain accepts every local part. Mail with no reply id is token `Absent` and the trust function rejects it on the webhook grade.
