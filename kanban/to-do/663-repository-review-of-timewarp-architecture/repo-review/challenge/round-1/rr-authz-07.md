# RR-authz-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-authz-07 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims the chat key check and model list make outbound calls with no per-user limit. I'll read the cited handlers and any admission or rate-limit that might already cover them.

RR-authz-07 Uphold

The missing per-user limit is in the code. `AgentChatAdmission` is the only per-principal gate (2 concurrent, 30 per minute), and `TryAdmitAsync` is called only from `CompleteAgentChat.Handler` (`complete-agent-chat-handler-application.cs:74-80`). The four probe paths do not take a lease: `UserChatTarget.SetAsync` (`user-chat-target-application.cs:169-171`), `SiteChatTarget.SetAsync` (`site-chat-target-application.cs:196-198`), `ListUserChatTargetModels.Handler` (`list-user-chat-target-models-handler-application.cs:70-72`), and `ListChatTargetModels.Handler` (`list-chat-target-models-handler-application.cs:65-67`).

Trigger (produced). A default human member has `profile.write` (`role-permission-seed-application.cs:30-34` and `:71-74`). `PUT api/users/current/chat-target` and `POST api/users/current/chat-target/models` both require that permission and a session scheme. The stored BYOK mode defaults to `Allow` (`site-settings-entity-type-configuration-infrastructure.cs:67-69`; `UserChatTarget.ReadModeAsync` uses the same fallback). `Off` returns before the probe. An acceptable target is an absolute `https` URL with no userinfo, query, or fragment (`chat-target-fields-contracts.cs:66-87`); the port is whatever the URL carries, and `ChatTargetOutbound.ConnectAsync` dials that port. A key of 8 to 512 non-space characters is enough. The abuse limiter’s only windows are principal registration, payment challenge, and Entra tenant lookup; every other path, including these two, gets `GetNoLimiter` (`abuse-rate-limiting-module-server.cs:92-113`). No other rate limiter covers them.

Impact. Each such call makes the server GET the caller’s URL on the shared outbound client, with one 10-second budget (`chat-target-probe-server.cs:44`, `:62-70`, `:94-107`). `ChatTargetOutboundAddress.IsBlocked` refuses loopback, private, CGNAT, link-local, metadata, and the other ranges in that file, and redirects are off. A 4xx body is read up to 4096 bytes and the text returned to the caller is scrubbed to 200 characters (`Scrub`, lines 382-385). A successful key check does not read the body. A successful model list returns the parsed `data[].id` strings. For a URL of the caller’s choice, `ShapeFor` selects the OpenAI-compatible shape, whose `PageAfterParameter` is null, so the list loop stops after one page of at most `MaxListBodyBytes` (1 MiB). The 10-page cap (`MaxListPages`) runs only when the shape has `PageAfterParameter`, which is the Anthropic preset alone (`chat-target-providers-contracts.cs:63-70` and `:77-78`). That is a bound on one request. Nothing bounds how many of these requests one member runs at once.

The remedy holds. A lease in those four operations uses the principal id they already resolve. `IChatTargetProbe` has no principal argument, so the lease cannot live inside `ChatTargetProbe` until that argument exists. Chat completions reach the same outbound client through `AiChatClientFactory` (`ai-chat-client-factory-server.cs:76`) and are already admitted in `CompleteAgentChat`.

ORACLE_RESULT: Done

Status: complete
