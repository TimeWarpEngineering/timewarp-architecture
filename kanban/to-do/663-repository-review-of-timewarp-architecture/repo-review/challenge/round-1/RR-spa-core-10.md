# RR-spa-core-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-10 against the review standard, the finding's evidence, and the cited code.

The Design text and the token path disagree on paper. I'll check the default provider and the other Design regions the finding cites.

RR-spa-core-10 Revise

The MSAL and visibility drift is real. The evidence sentence and the remedy both overreach.

`base-api-service.cs:2` and `:9-10` say the SPA acquires tokens through MSAL and that MSAL owns caching and refresh. The tree has no MSAL type and no Microsoft Authentication package. `program.cs:167-169` registers `MockAccessTokenProvider` or `NoOpAccessTokenProvider`. The default, `NoOpAccessTokenProvider` (`no-op-access-token-provider.cs:24-28`), returns `AccessTokenResultStatus.RequiresRedirect` and an empty token. `CreateAcquireBearerToken` (`base-api-service.cs:66-67`) forwards a string only when `TryGetToken` succeeds. `program.cs:10`, `identity-session-authentication-registration.cs:7`, `mock-authentication-defaults.cs:11`, and `sign-in-state.sign-in-with-microsoft-365.cs:6` describe a passkey cookie or a backend-for-frontend challenge.

`base-auth-api-service.cs:8` calls that acquire function an "MSAL adapter". It does not say MSAL caches or refreshes tokens. The rest of that Design matches the code: `WebServerApiService` derives from this type (`web-server-api-service.cs:15`), and the type only forwards constructors.

Both pipeline Design lines (`pre-pipeline-notification-request-pre-processor.cs:9`, `post-pipeline-notification-request-post-processor.cs:8`) say the type is public because generated closed types name it. Both classes are `internal` (lines 14 and 13). `TrackEventBehavior` is `internal` (`track-event-behavior.cs:26`) and is registered with the same `MediatorBehavior` attribute (`mediator-behaviors.cs:17`). The post-processor is used: `IncrementCountNotificationHandler`, `AssistantIdentityRefreshHandler`, and `ChatTargetRefreshHandler` subscribe to `PostPipelineNotification`. Nothing subscribes to `PrePipelineNotification`.

`mock-authentication-registration.cs:13-15` has a `<paramref>` inside a `//` comment, and a blank comment line splits "must be the" from "REAL host environment". The rule in that region matches `program.cs:7-10` and `mock-authentication-defaults.cs:8-12`.

Trigger: produced. These files ship in the web project of every generated app.

Impact: a Design region is an intent source. The MSAL sentences describe a token cache the default provider does not have. The public sentences describe a visibility constraint the same generator does not impose on `TrackEventBehavior`. The broken mock sentence still states the real environment rule.

Corrected claim: Opportunity. Replace the MSAL clauses in `base-api-service.cs` (lines 2 and 9-10) and the "MSAL adapter" words in `base-auth-api-service.cs:8` with the `IAccessTokenProvider` acquire path and the default `NoOpAccessTokenProvider`. Keep the per-call acquire and the missing-token path in that Design. Delete the sentence "Public because generated closed types reference this type by name" in both pipeline files and leave both types `internal`. Join the split mock-registration sentence and drop the `paramref`. `BaseAuthApiService` stays because `WebServerApiService` derives from it. The pre-processor file is unused only as the publisher of `PrePipelineNotification`, which has no handler. The same public sentence on the live post-processor still has to be removed.

Status: complete
