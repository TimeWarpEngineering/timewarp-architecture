# RR-hosts-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-05 against the review standard, the finding's evidence, and the cited code.

The revised claim is that the chat page is developer-only while the hub stays open. I'll read the challenge rules and the cited hub, contract, and page code.

RR-hosts-05 Uphold

The revised claim holds. The chat page requires `PermissionIds.DeveloperAccess`, and the hub at `/chat-hub` does not.

`ChatPage.razor.cs:15-17` sets that policy on both `[Page]` and `[Authorize]`, with the description "Developer chat demo." `program.cs:360` is `MapHub<ChatHub>(ChatHubConstants.Route)` with neither `RequireAuthorization` nor `AllowAnonymous`. `ChatHub` (`chat-hub-server.cs:16`) has no `[Authorize]`. `web-server-authentication.cs:58-68` adds named policies only. A search of this tree finds no `FallbackPolicy`. The health check on the previous line states `AllowAnonymous`; the hub states nothing. YARP's `WebRoute` catch-all forwards `{**catch-all}` to web-server, so `/chat-hub` is on the public origin.

`SendMessage.Command.User` is caller-supplied. The validator (`send-message-contracts.cs:25-29`) only requires non-empty user and message, and `FluentValidationBehavior` is the server pipeline. The handler copies that name into `Clients.All` (`chat-hub-service-server.cs:23-31`). The abuse limiter (`abuse-rate-limiting-module-server.cs:89-113`) limits registration, payment, and Entra tenant lookup, then returns `GetNoLimiter` for every other path, including this hub. No hub filter, assembly `[Authorize]`, or mediator auth behavior sits in front of `SendMessage`.

Trigger and impact match the code: a SignalR client that can reach the site can invoke `SendMessage` and broadcast any non-empty name to every connection. That includes a developer sitting on the authorized page. The page gate never runs for that request.

The evidence-gap label is right. Hub, contract, and handler Design regions do not say whether `/chat-hub` is meant to be open or closed. The page policy covers `/Chat` only. TWA0013 applies to `[ApiEndpoint]` contracts, and this command has no `[ApiRoute]`. The OpenAPI exclusion text (`web-server-open-api-excluded-routes.cs:55-61`) also names the negotiate and connection routes without an access choice.

The remedy is usable. `developer.access` is a real server policy (`permission-policy-registration-contracts.cs:28-33`, seeded on the Developer role). Requiring it, taking the sender name from the signed-in principal, adding a length rule, and replacing `exception.Message` (`send-message-handler-application.cs:30-37`) are the closing steps. `ChatHubConnection` (`chat-hub-connection.cs:40-43`) builds the URL with no cookie or token. `BlazorSettings.RenderMode` defaults to `InteractiveAuto` and can be set to `InteractiveServer`, and in those server runs the circuit would be refused until that client forwards the session. The owner can still record an open hub with `AllowAnonymous` and a Design line. Nothing in the code decides that.

Status: complete
