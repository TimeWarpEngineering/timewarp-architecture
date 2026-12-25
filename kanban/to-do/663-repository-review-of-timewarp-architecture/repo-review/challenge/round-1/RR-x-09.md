# RR-x-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-x-09 against the review standard, the finding's evidence, and the cited code on master.

RR-x-09 Uphold

Trigger holds, and it is constructed. `NumberOfHeros` is an `int` (`superhero-request-contracts.cs:11`). `GetSuperheroAsync` loops `1 <= NumberOfHeros` and adds one `SuperheroDto` per pass (`superhero-service-server.cs:60-74`). Nothing clamps the count. The in-repo caller sends `5` (`superhero-state.fetch-superhero.cs:39`). A call that asks for about two billion is not produced by this tree.

Impact holds. Each pass allocates a DTO plus name and power strings into an unbounded `Collection` before any send. There is no `MaxSendMessageSize` (the default send cap is unset) and the receive cap does not apply to a one-field request. `CallContext` is unused, so cancel does not stop the loop. At `int.MaxValue` the counter wraps in the default unchecked context and the condition stays true, so that one value does not even finish at two billion iterations. The process runs out of memory first on any realistic heap.

The call is anonymous. The gRPC tree has no `Authorize` attribute. `program.cs` maps `SuperheroService` with `RequireCors` only (`:59`). The pipeline is routing, gRPC-Web, and CORS (`:55-57`). Service defaults add no authentication. `AnyPolicy` is `AllowAnyOrigin`, `AllowAnyMethod`, and `AllowAnyHeader` (`any-policy.cs:31-34`), which is not an access rule. Non-browser clients ignore CORS.

It ships in every app generated with `grpc`. That flag defaults to true, and `template.json:83-85` drops `source/container-apps/grpc/**` only when the flag is false.

These do not defeat it. Zero and negative counts allocate nothing. Published Compose and Kubernetes ingress currently answers gRPC with 400 before the handler (RR-hosts-02: HTTP/2-only server, plain HTTP/1.1 proxy), and the published gRPC port is internal-only (`ingress-resource.cs:134-135`). Run mode still reaches the handler over HTTPS, and any HTTP/2 client that can open the internal port does too. A smaller count than two billion can exhaust a container limit. That narrows the external published path. It does not remove the unbounded allocation.

The remedy holds. Cap the count and test the cap, or delete the superhero sample. The Design region says this body is a demo that generated apps replace (`superhero-service-server.cs:6-9`). Deletion also closes the sample group in synthesis. No analyzer is warranted for one demo method.

ORACLE_RESULT: Done

Status: complete
