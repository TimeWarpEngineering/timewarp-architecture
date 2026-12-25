# RR-x-03 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-03 against the review standards, the finding's evidence, and the cited code.

The claim is that rate limits are a hand-kept path list and several costly routes are missing. I'll read the limiter and the cited routes in the master tree.

The limiter is a fixed path list that exempts everything else. Next I’ll check the cited routes, pipeline order, and whether another limit already covers them.

RR-x-03 Revise

The hand-kept list is real. `CreatePartition` matches seven paths and then returns `GetNoLimiter("exempt")` (`abuse-rate-limiting-module-server.cs:57-76`, `:113`). Six are literals; the seventh is `ResolveEntraTenant.Route` (`api/settings/entra-tenant`). `NormalizePath` only trims slashes (`:75-76`). The `is` / `==` checks are case-sensitive. This repo sets no `LowercaseUrls`. `UseRateLimiter` is at `program.cs:318` and `UseAuthentication` is at `:322`, so the partition key can only be the remote address (`ClientKey`, `:72-73`). The Design region rejects `RequireRateLimiting` because FastEndpoints metadata was found unreliable (`:8-13`).

Checkout create and complete are anonymous and absent from that list, in all three forms: `api/checkout/sessions` and `.../complete`, ACP `MapPost(SessionsPath)` (`acp-checkout-adapter-server.cs:50`), and UCP `MapPost(SessionsPath)` (`ucp-checkout-adapter-server.cs:73`). Create writes an in-memory store. `IsExpired` is true only for `ReadyForPayment` (`checkout-session-application.cs:58-62`), and finished sessions stay until a day after expiry (`checkout-session-store-application.cs:26`, `:58-66`). `TryAdd` then refuses at `MaxOpenSessions` (default 1000). One client can fill that cap; later creates get 503. Complete calls `PaymentGate.EvaluateAsync` (`checkout-service-application.cs:200-202`), and a signature is sent to the facilitator (`payment-gate.cs:175-185`, `http-facilitator-client.cs:60`). Lightning invoice issuance has its own limiter. The facilitator calls do not.

`POST api/analytics/events` is anonymous (`track-event-contracts.cs:23-26`). The handler logs `EventName` and uses it as a metric tag (`track-event-handler-application.cs:42-47`). The validator only requires a non-empty name (`:43-45`).

`POST /mcp` is anonymous (`mcp-endpoint-server.cs:61-71`). `list_api_operations` calls `GetOpenApiDocumentAsync` on every call (`mcp-tools-server.cs:287-291`). Caching was not checked. That cost stays a hypothesis.

Two cited gaps are the wrong entries for this list. Feedback submit and upload require authorization. A pending upload is at most eight files of 5 MiB (`feedback-attachment-rules-contracts.cs:20-24`, `upload-feedback-attachment-handler-application.cs:108-113`), and submit links them (`submit-feedback-handler-application.cs:193`), which clears that count. Chat key check and model list call `ChatTargetProbe` (up to 10 pages of 1 MiB inside 10 seconds, `chat-target-probe-server.cs:38-44`, `:85-98`). `AgentChatAdmission` is taken only by `CompleteAgentChat` (`complete-agent-chat-handler-application.cs:74-80`).

The trigger "every new route starts with no limit unless someone remembers this file" is too wide. `BrowserLogRateLimiter` caps the anonymous browser-log write and its Design says it is deliberately not this module (`browser-log-rate-limiter-application.cs:6-11`). `LightningInvoiceLimiter` and `AgentChatAdmission` are the other existing limits. Checkout has none of them. The impact "open-ended storage" does not match the checkout store: the harm is a shared 503 once the cap is full. Log volume and metric tags are the analytics impact. Facilitator calls are the complete-route impact.

Corrected claim: Opportunity. The abuse limiter is a hand-kept, case-sensitive list of seven paths, and every other path is unlimited. It runs before sign-in and counts by address. Anonymous checkout create and complete, in the neutral, ACP, and UCP forms, are missing: create can fill `MaxOpenSessions` (closed sessions count) and then every create returns 503; complete can call the facilitator without a path limit. Anonymous analytics events can write unbounded log lines and metric tags. `/mcp` `list_api_operations` reloads the API document per call; whether that is cached is still a hypothesis. A different letter case of a listed path misses the exact compare; that bypass is constructed, and no request was sent. Feedback submit/upload and the chat key check and model list need a limit after sign-in, keyed by account (`AgentChatAdmission`, or the same lease inside `ChatTargetProbe`, for the probes). They are not rows for this list. Fix: declare a limit or a stated exemption where each anonymous write is declared, and read that marker from the matched endpoint only after confirming it is present for both generated contracts and the hand-mapped checkout and MCP routes. Recurrence: an endpoint walk that fails an anonymous write with neither. A mixed-case case belongs in the abuse tests. The hand-mapped access-rule walk stays RR-hosts-05.

ORACLE_RESULT: Done

Status: complete
