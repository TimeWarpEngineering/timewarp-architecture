# RR-slices-06 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-06 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding says an anonymous analytics write logs and tags whatever event name it is given. I'll check the contract, the handler, who calls it, and whether anything else limits the name.

RR-slices-06 Uphold

The public `POST api/analytics/events` endpoint accepts any non-empty event name and writes that string into an information log and a metric tag. The route is anonymous on purpose, and nothing else bounds the name or the call rate.

`TrackEvent` carries `[EndpointAllowAnonymous]` (`track-event-contracts.cs:23`). The FastEndpoints emitter writes `AllowAnonymous()` only for that attribute (`fast-endpoint-emitter.cs:144-146`). The ingress publishes the prefix: `goldens/ingress/WebServerApiRoutePrefixes.g.cs:18` is `api/analytics`. Antiforgery validates only endpoints that carry antiforgery metadata, so a JSON POST is not stopped there. The validator (`track-event-contracts.cs:41-45`) is only `RuleFor(EventName).NotEmpty()`, and the endpoint test rejects an empty name. There is no maximum length and no allow-list. `Handle` logs `command.EventName` and adds it as the `event.name` tag (`track-event-handler-application.cs:42-47`). `ServiceDefaults` registers that meter for export (`service-defaults-extensions.cs:88`).

Log redaction does not erase this value. `AddLogRedaction` redacts only classified logger parameters, and the event-name parameter has `[TagName]` and no data classification (`log-redaction-extensions.cs:8-12`, `data-taxonomy.cs:10`). The handler test records the raw name in the log state and as the counter tag.

`AbuseRateLimitingModule` defines three policies (`abuse-rate-limiting-module-server.cs:37-41`) and applies them only to registration, payment-challenge, and Entra tenant lookup (`:57-70`, `:92-113`). Every other path, including this one, gets `GetNoLimiter`. `Enabled` defaults to true (`abuse-rate-limit-options-application.cs:46`).

Trigger, constructed: a caller posts many distinct names, one very long name, or a name that contains personal data. The SPA sends action `FullName` values (`track-event-behavior.cs:68`), a closed set. The open write is any other client of the public route.

Impact holds. Each accepted name is an information log and a metric label. OpenTelemetry 1.22.0, the pin in `Directory.Packages.props:290`, applies a default meter cardinality limit of 2000 (`OpenTelemetry.xml`, `MetricStreamConfiguration.CardinalityLimit`), which this host does not change. That caps series after 2000 distinct names and leaves the log line, the exported label text, and the request rate uncapped. Kestrel’s default body limit is the practical length cap. One name that contains an email or other personal data is stored in the log.

The remedy fits the code. An allow-list has to be the action `FullName` values the client already posts, or a length-capped identifier pattern that still accepts those names (letters, digits, `.`, and `+`). Adding `api/analytics/events` to the abuse limiter matches the existing per-route limiter. A validator test can lock the name rule.

Status: complete
