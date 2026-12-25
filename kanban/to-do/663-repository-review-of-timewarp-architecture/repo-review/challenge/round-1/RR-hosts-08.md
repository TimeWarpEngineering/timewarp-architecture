# RR-hosts-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-08 against the review standard, the finding, and the cited code. Reading those sources first.

RR-hosts-08 Uphold

The three claims match `HttpApiService` at the master snapshot. `GetResponse` (`http-api-service.cs:62-89`) catches only `OperationCanceledException` and turns it into a 499 problem titled "Operation Cancelled" with detail "The request was cancelled." `IApiService`'s Design region says callers pattern-match that `OneOf` instead of catching. A connection failure leaves `HttpClient` as `HttpRequestException`, which is not caught. `resource-reference-type.cs:91` catches that exception, and `ApiHandler` (`api-handler.cs:86-90`) logs any other exception and rethrows it, so the main action path never reaches `HandleError`.

The same catch also swallows the client's own timeout. Named SPA clients in `program.cs` do not set `Timeout`, so the default is 100 seconds. When that timer fires, `HttpClient` throws `TaskCanceledException` (an `OperationCanceledException`) while the caller's token stays uncancelled, and this method reports it as a user cancel. `ApiHandler`'s own cancel catch does not see that case, because `HttpApiService` has already converted it to a problem. The existing test `Maps_cancellation_to_499_problem` only cancels the caller's token.

`ApplyBearerTokenAsync` (`http-api-service.cs:146-159`) writes a non-null token onto `HttpClient.DefaultRequestHeaders.Authorization` and does nothing when the next acquire returns null, so the old bearer stays on the client this service keeps. `BaseApiService`'s Design region says a missing token degrades to anonymous. `WebServerApiService` is scoped and creates that client once, so later calls share it. `Does_not_set_bearer_when_acquire_returns_null` starts from a fresh client and does not cover token-then-null. `NoOpAccessTokenProvider` never returns a token, and `MockAccessTokenProvider` always returns `"dummy-token"`, so this app does not produce that sequence. The finding already marks that third trigger constructed. `HttpApiService` is public on packable `TimeWarp.Foundation.Contracts`, so a caller that passes a real acquire delegate can hit it. `TestApiService` pins the header and passes a null acquire; the method returns before touching headers, so the per-request fix does not have to clear that pin.

Returning a connection failure as a problem, splitting a timeout from a caller cancel by checking the caller's token, and setting the bearer on the outgoing request are the changes that match this code. The Design note that an unexpected problem-body failure must surface applies only to the `JsonException` / `InvalidOperationException` filter in `HandleProblemResponse`, not to a connection failure.

Status: complete
