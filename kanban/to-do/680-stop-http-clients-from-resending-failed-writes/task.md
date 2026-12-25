# Stop HTTP clients from resending failed writes

## Description

Every server HTTP client built with the service defaults retries failed requests, including POST, PUT, PATCH and DELETE. A write that succeeded but answered slowly or with an error is sent again, so one request can create two roles or two feedback items.

Findings: RR-hosts-01, from the repository review in task 663 (candidate T18).

## Propagation

required

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `source/container-apps/aspire/projects/aspire-service-defaults/service-defaults-extensions.cs:64` calls `AddStandardResilienceHandler()` with no options. Its default retries 408, 429, 5xx, connection failures and attempt timeouts for every method, up to 3 more times.
- `source/container-apps/web/projects/web-server/web-server-http-clients.cs:36` builds the web server's client to itself on that pipeline, so page actions during interactive server rendering go through it.
- Nothing in the repository calls `DisableForUnsafeHttpMethods`.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-hosts-01.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Configure the standard handler with `options.Retry.DisableForUnsafeHttpMethods()`. Suppress `EXTEXP0001` at that call only.
- GET and other safe requests keep their retries.
- Keep the chat and Entra clients' removal of the handler (`source/container-apps/web/features/agent-chat/chat-target-outbound-server.cs:89`, `source/libraries/timewarp-identity/settings/entra-tenant-resolver.cs:246`). They need it because of the attempt timeout, not only the retries.
- State in the Design region why writes are not retried.

## Checklist

- [ ] Turn off retries for unsafe methods in the service defaults.
- [ ] Test a client built through `AddServiceDefaults`: a POST answered with 500 is sent once, and a GET answered with 500 is still retried.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

The suppression must pass `dev check-analyzer-exceptions`. This code ships in generated apps, so run `dev template-smoke`.

## Session

- Created: 3318807 (2026-12-25)
