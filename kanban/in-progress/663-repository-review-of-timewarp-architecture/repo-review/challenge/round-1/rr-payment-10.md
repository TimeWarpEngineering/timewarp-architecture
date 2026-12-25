# RR-payment-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-payment-10 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding claims three parser throws become a 500. I'll read those methods and how callers handle the exceptions.

RR-payment-10 Uphold

The three throws are real, they leave the `Try*` methods, and on an anonymous tip they become a server error. `SubmitTip` and `SubmitTipPost` are `[EndpointAllowAnonymous]`. `PaymentGate.EvaluateAsync` catches only `JsonException` around `JsonDocument.Parse` of the signature. The tip handler does not catch. Outside Development, `program.cs` has no exception handler on this path, so the response is an empty 500. A returned null or a failed lookup is HTTP 402 with a reason. No `TryConsume` runs before these throws.

`MppCredential.TryParse` (`mpp-credential.cs:47-76`) catches only `JsonException`. `MppChallenge.ReadString` (`mpp-challenge.cs:109-112`) and the `source` read call `GetString` after a `ValueKind == String` check. `JsonDocument.Parse` accepts the escape `\ud800`. `GetString` then throws `InvalidOperationException` (unpaired UTF-16; the boundary scratch on .NET 11, and `Utf8JsonReader.GetString`). That exception is outside the catch. `MppRail.VerifyAsync` calls `TryParse` with no catch, and only when MPP is offered (`payment-gate.cs:115-122`). The Design region at `mpp-credential.cs:8-10` says `TryParse` never throws on client input and returns null with a reason.

The same `GetString` is `LightningExactScheme.ReadString` (`lightning-exact-scheme.cs:292-297`). `IsLightningPayload` reads `accepted.network` before the network compare, and `SettleAsync` reads `payload.invoice`, both only when x402 Lightning is offerable. A lone surrogate in either string throws before `Bolt11Invoice.TryParse`.

`Bolt11Invoice.TryParse` accepts an `x` field of 1 to 12 five-bit words (`bolt11-invoice.cs:104-107`) and calls `TimeSpan.FromSeconds` on that `long`. `TimeSpan` holds about 9.223e11 seconds. A 40-bit count is above that and throws `ArgumentOutOfRangeException` inside `TryParse`, before the wallet lookup. A 39-bit count (at least 2^38 seconds, about 8710 years) fits in `TimeSpan`. `ExpiresAt` (`bolt11-invoice.cs:42`) is `Timestamp + Expiry`, and every BOLT11 timestamp is a non-negative 35-bit unix time, so that sum is past year 9999 and throws `ArgumentOutOfRangeException`. `SettleAsync` reads it only when the lookup omits `expires_at` (`lightning-exact-scheme.cs:257`, `ReadUnixTime`). Both sites are in the finding's locations. The checksum is checked first, and a caller can compute it. This path is x402 Lightning only. MPP lightning parses the wallet's own invoice.

`NostrEvent.TryRead` (`nostr-event.cs:151-154`) calls `TryGetInt64` and `TryGetInt32` with no `ValueKind` check. Both throw `InvalidOperationException` when the token is not a number (the method contract, and the same scratch). A string `created_at` or `kind` is that case. The Design region at `nostr-event.cs:10-11` says `TryRead` never throws on relay JSON. `NwcClient.RequestAsync` calls `TryRead` with no catch. `CallAsync` catches `NwcException`, `WebSocketException`, and `IOException` only. `LightningExactScheme` catches `NwcException` and a timeout `OperationCanceledException` only, so a bad relay frame during `make_invoice` or `lookup_invoice` fails the anonymous request that is waiting on it. A tag string holding `\ud800` throws at `GetString` (`nostr-event.cs:177`) the same way.

No org client or relay emits these values. The constructed label matches that. The remedy holds: a reader that returns null for a wrong type or an unreadable string keeps the existing 402 mapping, and an expiry above a limit that fits both `TimeSpan` and `DateTimeOffset` makes `TryParse` return null. Catching `InvalidOperationException` beside `JsonException` in these `Try*` methods is enough for the JSON sites. The shared reader is the check that also covers the same class on the identity and authz parsers.

ORACLE_RESULT: Done

Status: complete
