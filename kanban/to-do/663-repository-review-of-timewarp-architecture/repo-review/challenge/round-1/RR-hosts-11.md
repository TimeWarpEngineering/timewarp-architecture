# RR-hosts-11 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-11 against the review standard, the finding's evidence, and the cited code.

The finding lists several unused projects, types, and settings. I'll check each claim against the master tree.

RR-hosts-11 Revise

The unused package surface, the unused YARP alias, the unmapped Greeter and Hello samples, and the unbound settings are real. The empty projects are layer slots, and the proto exporter is unregistered on purpose. "No use," "every generated app," and "mapped or go" do not hold as written.

`PhoneNumberValidator<T>` (`phone-number-validator.cs:16`) has no caller under `source/` or `tests/`. `foundation-contracts.csproj:14` references `libphonenumber-csharp` with no `PrivateAssets`, and `global-usings.cs:10` imports `PhoneNumbers` only for that file. `.template.config/template.json:67` excludes `source/foundation/**`, so this ships in the `TimeWarp.Foundation.Contracts` package. Every consumer restores the library.

`TryAddApplicationPart` (`mvc-builder-extensions.cs:19`) has no caller. Nothing else mentions `IMvcBuilder`, `AddControllers`, or `MapControllers`. The type ships in `TimeWarp.Foundation.Server` (`foundation-server.csproj:3`, `FrameworkReference` at `:17`).

`ServiceNames.YarpServiceName` (`service-names.cs:19`, value `"yarp"`) is read only to initialize `Constants.YarpProjectResourceName` (`constants.cs:73`). That constant has no reader. The AppHost registers the proxy as `YarpResourceName` = `"ingress"` (`constants.cs:74`, `ingress-resource.cs:233`). `constants.cs:11-12` says that literal must equal `IngressServiceName` so TWA0007 accepts it. TWA0007 (`aspire-resource-name-analyzer.cs:52-58`) allows every `ServiceNames` string value. It does not require `"yarp"`.

`program.cs:59` maps only `SuperheroService`. `GreeterService` and `HelloService` are never mapped. `greet.proto` is still compiled (`grpc-server.csproj:14`, `GrpcServices="Server"`). `IHelloService`, `HelloRequest`, and `HelloResponse` compile into `grpc-application` (`i-hello-service-application.cs:18`, `feature-filename-grammar.g.props:40-42`). The greeter Design (`greeter-service-server.cs:14`) says a `MapGrpcService<GreeterService>` line in `program.cs` is inactive. That line is absent.

`ProtobufGenerationHostedService` is not registered. Its Design (`protobuf-generation-hosted-service-server.cs:8-9`) says registration is opt-in because schema export is dev-time. `StartAsync` writes `protos/superherocservice.proto` (`:38-40`). `ISuperheroService`'s Design (`i-superhero-service-contracts.cs:7`) names this class as that exporter. `grpc-server.csproj:7-10` suppresses CA1848 and CA1849 for it. Mapping it would write a file on every server start.

`AzureAd` (`appsettings.json:28-34`, comment says legacy) appears in no `.cs` file. The Cosmos block (`appsettings.Production.json:3-11`) matches no package and no `.cs` identifier. `Directory.Packages.props` has no Cosmos package. `SampleOptions` is validated on start (`web-server-settings.cs:21-22`, `sample-options-validator.cs:18`) and nothing reads `SampleOption`. The same section is in both web integration-test `appsettings.json` files. `web-authn-options-application.cs:14-16` cites it as the options type that stays inside web-server.

`api-domain`, `grpc-domain`, and `grpc-infrastructure` have no types. Each folder is a csproj plus a three-line Purpose region (`global-usings.cs`), not a four-line usings file. `api-domain.csproj` also has `<Folder Include="entities\" />`. `grpc-domain.csproj` and `grpc-infrastructure.csproj` reference the foundation layer. No `*-domain.cs` or grpc `*-infrastructure.cs` exists, so the grammar compiles nothing else into them. They are the domain and infrastructure targets in `feature-filename-grammar.g.props` (`api` line 17, `grpc` lines 17-18) and in `architecture-package-model.cs:90-98`, and `api-application.csproj:13`, `grpc-application.csproj:7`, and `grpc-server.csproj:30` reference them. `api-infrastructure` is not in this set: it compiles `agent-bearer-stores-module-infrastructure.cs`. Template flags `api` and `grpc` default to true and exclude those trees when off (`template.json:83-105`, `:197-208`).

Corrected claim: Opportunity. A package validator nobody calls, an unused service-name alias, two unmapped gRPC samples, and three settings with no consumer.

Trigger. `PhoneNumberValidator<T>` and `MvcBuilderExtensions` ship in the foundation packages today. `YarpServiceName` / `YarpProjectResourceName` are unread, while the registered resource name is `"ingress"`. Greeter and Hello are never mapped, and `greet.proto` still generates server code. `AzureAd` and the Cosmos section bind to nothing. `SampleOptions` fails startup validation and no code reads the value. The three layer projects contain no types. They remain the grammar and package-model targets.

Impact. Contracts consumers restore `libphonenumber-csharp` for a validator with no call site. `"yarp"` is not the ingress resource name. The unmapped samples and the two unbound sections look live. Removing the `SampleOptions` section and leaving the validator throws at boot.

Fix. Delete `PhoneNumberValidator<T>`, the `libphonenumber-csharp` reference, and the `PhoneNumbers` global using. Delete `MvcBuilderExtensions`. Delete `YarpServiceName` and `YarpProjectResourceName`. Keep `YarpResourceName` and `IngressServiceName`. Delete the hello slice, the greeter slice, and the `greet.proto` item, or map both services. Leave `ProtobufGenerationHostedService` unregistered. Delete it only together with the superhero Design sentence and the CA1848/CA1849 suppressions. Delete `AzureAd`, the Cosmos section, `SampleOptions`, its validator, the `WebServerSettings` registration, and the two test `appsettings.json` sections, and adjust the WebAuthn Design sentence that cites it. Keep the three layer projects and add a Design line that they are empty layer slots.

Recurrence. A proposed `ganda repo audit` check for configuration sections that no binder reads.

Status: complete
