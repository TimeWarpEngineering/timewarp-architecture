# RR-spa-core-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-spa-core-07 against the review standards, the finding's evidence, and the cited code.

The handler puts `Exception.Message` in the title. Next I’ll trace who publishes that notification and what those messages actually contain.

RR-spa-core-07 Revise

Corrected claim: Opportunity. Every non-cancellation action exception is shown to people as the shell error-bar title. That includes library text. It also includes at least one sentence written for people. The exception is already logged before this handler runs.

`ExceptionNotificationHandler.Handle` passes `exceptionNotification.Exception.Message` to `AddMessage` as the title (`notification-state.exception-notification-handler.cs:35`). `MessageBars.razor` renders that title. The file's Design records this shape, so it is an Opportunity. Error bars are not auto-dismissed (`notification-state.cs:111`).

Trigger, produced. `StateTransactionBehavior` in TimeWarp.State 12.0.0-beta.26 logs a warning with the exception, then publishes `ExceptionNotification`, for every action exception other than cancellation. Callers that reach it:

- A handler bug, and the design-system demo `CounterState.ThrowException("Demo exception dispatched from the Design System.")`.
- Client validation. `ApiHandler` throws `ValidationException` (`api-handler.cs:121`). FluentValidation 12.2.0 sets the message to `Validation failed:` plus each property and severity. `ApiHandler` logs that exception and rethrows (`api-handler.cs:87-90`).
- A dropped network. `HttpApiService.GetResponse` converts only `OperationCanceledException` into problem details. `HttpRequestException.Message` is `An error occurred while sending the request.`
- gRPC with no error branch (`superhero-state.fetch-superhero.cs:43`). `RpcException.Message` is `Status.ToString()`, which includes the detail and the debug exception's own message: type names and `Error starting gRPC call.`
- A disconnected browser circuit during a passkey ceremony. `web-authn-js-module.cs` throws `InvalidOperationException` with `The browser circuit disconnected during the passkey ceremony.` The sign-in handler does not catch it.

Impact that holds: people read `Validation failed: …`, a gRPC `Status(StatusCode=…)` string, or a null-reference message in the shell bar.

Impact that does not hold: the bar does not name an internal host when the page runs on the server. Default render mode is `InteractiveAuto` with prerender, so the page does run on the server, and server clients use `https+http://{service}`. The text this handler displays is `Exception.Message`. For a failed send that string is `An error occurred while sending the request.` `SocketsHttpHandler` does not put the host in it. Service discovery's round-robin selector throws `The endpoint collection contains no endpoints` when the list is empty, and the pass-through provider adds an endpoint before that. The host stays in logs and in the connection pool's `ToString()`, not in the bar.

Remedy that does not hold: another log in this handler. The behavior already logged the exception, and `ApiHandler` logged it again before rethrowing. One fixed title for every exception would also hide the circuit-disconnect sentence and the design-system demo message.

Fix: use a fixed title for library and framework exceptions. Keep the sentences written for people, or publish them through the existing outcome or problem path, as passkey DOM failures already do. Leave logging on `StateTransactionBehavior`. Recurrence: a test that a `ValidationException` and an `HttpRequestException` are not the bar title, and that the circuit-disconnect sentence still reaches a bar.

Status: complete
