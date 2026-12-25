# RR-hosts-12 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-12 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims two Design regions disagree about the enumeration converter. I'll read those files and how the converter is actually registered.

RR-hosts-12 Revise

The factory sentence is stale. The impact does not occur, and the registration text it disagrees with is the one the code and the test follow.

`enumeration-json-converter-factory.cs:6-8` says one registration on `ContractSerializationDefaults.Apply` covers every `Enumeration` subclass. `Apply` (`contract-serialization-defaults.cs:35-42`) adds only `JsonStringEnumConverter`. Lines 14-17 of that file say `EnumerationJsonConverterFactory` is not registered there. `enumeration.cs:30-34` says the same and tells each app to add the factory to its own `JsonSerializerOptions`. `contract-serialization-defaults-tests.cs:12-16` asserts the shared options do not contain that factory. The domain round-trip (`enumeration-tests.cs:355-359`) constructs its own options and adds the factory. Nothing else calls `new EnumerationJsonConverterFactory()`.

No contract property is an `Enumeration`. `foundation-contracts.csproj` does not reference `foundation-domain`. The only product subclass is `CorsPolicy`, and the hosts pass it to CORS (`web-server/program.cs:221`, `api-server/program.cs:81`, `grpc-server/program.cs:42`). They do not serialize it on the contract seam. A reader who opens the type, or the seam options, is told to register the factory. The write shape "default JSON instead of the member name" is not a path this repo runs.

The MVC phrase is a separate stale sentence in the same Design region. Line 7 says the server host applies the defaults to MVC `JsonOptions` and `HttpJsonOptions`. `common-server-module.cs:17` records that MVC `JsonOptions` left with MVC `BaseEndpoint`. The only server call is `ConfigureHttpJsonOptions` (`common-server-module.cs:120-121`). `base-fast-endpoint.cs:13-14` says the contract ingress is generated FastEndpoints. The SPA host uses `Configure<JsonSerializerOptions>` (`web-spa/program.cs:254`).

Corrected claim: Opportunity (drift). In `source/foundation/foundation-domain/enumeration/enumeration-json-converter-factory.cs:6-8`, replace the claim that `ContractSerializationDefaults.Apply` is the registration that covers every subclass. `Apply` does not add this factory. Keep the declared-type sentence (`:9-10`). In `source/foundation/foundation-contracts/types/contract-serialization-defaults.cs:7`, drop MVC `JsonOptions` from the server-host list. Leave lines 14-17 as they are. Do not register the factory inside `Apply`.

Trigger. Both sentences are in the tree today. No contract carries an `Enumeration`, so the seam never writes one through these options.

Impact. A reader who stops on the factory sentence thinks the contract seam already writes `Enumeration` values by member name. The seam options do not include the factory. The MVC name points at a host options type the server no longer configures.

Fix. Edit those two sentences. The existing test already fails if `Apply` starts registering the factory.

ORACLE_RESULT: Done

Status: complete
