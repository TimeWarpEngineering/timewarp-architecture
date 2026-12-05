# Redaction markers for what page_context reads off the page

## Description

`page_context` returns a text summary of the page body via the page walk in
`services/page-surface-js-module.cs`. Nothing lets a component keep a region or a value out of
what the agent reads.

Add two markers the walk honors:

- `data-agent-hidden` — skip the element and its subtree.
- `data-agent-secret` — include the element but replace its value/text with `[redacted]`.

Apply them where secrets or personal data render today (xAI key status/suffix, passkey
details, any email or token display), and document them for component authors.

Prior art: vercel-labs/ui (UI SDK) uses the same two attribute names.

## Checklist

- [ ] Page walk honors both markers
- [ ] Mark existing sensitive regions
- [ ] Tests (page walk unit test, and a page_context integration test)
- [ ] Developer doc / skill note for component authors

## Notes

Follow-up from task 490 (Related follow-ups), 2026-11-14.

## Results
