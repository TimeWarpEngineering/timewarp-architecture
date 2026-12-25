# RR-tests-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-tests-11 against the review standard, the finding's evidence, and the cited code.

The finding says the gRPC server and the chat hub have no direct tests. I'll check that against the master tree and the related host findings.

RR-tests-11 Revise

The chat hub and the one mapped gRPC method have no caller in the tests. Greeter and Hello are unmapped, so a test per service is the wrong remedy, and RR-hosts-02 is the wrong removal trigger.

`grpc-server/program.cs:59` maps only `SuperheroService`. `GreeterService` (`greeter-service-server.cs:14`) records a `MapGrpcService<GreeterService>` line as inactive, and that line is absent. `HelloService` (`hello-service-server.cs:6`) is internal and unmapped. No test project references `grpc-server.csproj`. No test names `GreeterService`, `HelloService`, `SuperheroService`, `ChatHub`, or `SendMessageHandler`. `web-server/program.cs:360` is `MapHub<ChatHub>(ChatHubConstants.Route)` (`/chat-hub`) with no access assertion. `ChatPage.razor.cs:15-17` requires `PermissionIds.DeveloperAccess` on `/Chat` only.

`GetSuperheroAsync` (`superhero-service-server.cs:54-80`) loops `NumberOfHeros` times and fills random names. Its Design says callers must not expect stable data. `SendMessage` (`chat-hub-server.cs:25-36`) forwards the caller-supplied user, and `SendMessageHandler` (`send-message-handler-application.cs:23-37`) broadcasts it or returns `exception.Message`. No test records either path. A change to the hero count, the broadcast, or who may invoke `SendMessage` passes CI.

These tests do not call the server or the hub. `superhero-grpc-service-provider-tests.cs:23-81` captures `/GetSuperhero` on a fake handler and expects `RpcException`. `grpc-route-ingress-path-tests.cs:22-39` compares YARP path text. `superhero-response-serialization-tests.cs:18-55` serializes hand-built DTOs, so the wire shape is already locked and is outside this gap. The analyzer fixture `ChatHubConnection` (`spa-mediator-send-analyzer-tests.cs:145`) is a local class. `page-registry-tests.cs:37` lists the string `ChatPage`. The Aspire "Grpc" cases are the OTLP exporter. `logging-baseline-guard-tests.cs:38` reads grpc-server logging config.

Corrected claim: Opportunity. Nothing calls the mapped Superhero method or the chat hub. Greeter and Hello are unmapped.

Trigger. Produced. Only `SuperheroService` is mapped. The hub is mapped at `/chat-hub` with no test of who may call `SendMessage`. Greeter and Hello have no client.

Impact. The hero count and the hub broadcast can change and CI still passes. A change to Greeter or Hello changes no reachable call. Random names are the service's stated result, so a test cannot pin them. The DTO bytes are already covered.

Fix. Delete the greeter slice, the hello slice, and `protos/greet.proto` with RR-hosts-11. Leave RR-hosts-02 on the published HTTP/2 ingress of the mapped Superhero path. Add one running-server call that checks `SuperheroCollection.Count` against `NumberOfHeros`. After the RR-hosts-05 decision, add one anonymous hub caller and one signed-in hub caller.

Recurrence. The hub tests record that decision. Deleted services need none.

ORACLE_RESULT: Done

Status: complete
