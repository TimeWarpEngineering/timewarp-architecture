# Fix Blazor WebAssembly trim warnings the SDK hides

Lands-with: 654

## Description

Microsoft.NET.Sdk.BlazorWebAssembly sets SuppressTrimAnalysisWarnings, so a Release publish of web-spa passes --notrimwarn and leaves EnableTrimAnalyzer off. Silence from that publish is not evidence the app is trim-clean. Task 654 published once with the switch off. The hits below are that run. Do not put IL2026, IL2067, IL2070, IL2075, IL2104, IL3050, or IL3053 back on the root NoWarn.

Diagnostic command, warnings not errors, per-member trim detail:

```
dotnet publish source/container-apps/web/projects/web-spa/web-spa.csproj -c Release -p:SuppressTrimAnalysisWarnings=false -p:TrimmerSingleWarn=false -p:TreatWarningsAsErrors=false -p:CodeAnalysisTreatWarningsAsErrors=false -o /tmp/task-654-web-spa-trim --verbosity minimal
```

Exit 0. IL2104, IL3050, and IL3053 did not appear. This publish is trimmed WebAssembly, not Native AOT.

Roslyn trim analyzer on the web-spa compilation: 57. IL2026 46, IL2070 6, IL2075 5. All of them are under source/container-apps/web/projects/web-spa/.

ILLink on this repo's source paths: 67. IL2026 56, IL2070 6, IL2075 5.

- source/container-apps/web/projects/web-spa/components/page-agent-context.cs: 8
- source/container-apps/web/projects/web-spa/features/application/agent/form-prefill.values.cs: 7
- source/container-apps/web/projects/web-spa/features/application/agent/catalog-agent-schema.cs: 6
- source/container-apps/web/projects/web-spa/features/application/form-draft-state/form-draft-json.cs: 6
- source/container-apps/web/projects/web-spa/features/application/agent/catalog-agent-arguments.cs: 4
- source/container-apps/web/projects/web-spa/features/application/agent/relay-chat-client.cs: 3
- source/container-apps/web/projects/web-spa/program.cs: 3
- source/container-apps/web/projects/web-spa/features/admin/ai/pages/AiPage.razor: 2
- source/container-apps/web/projects/web-spa/features/application/agent/catalog-agent-contract-hints.cs: 2
- source/container-apps/web/projects/web-spa/features/application/agent/form-prefill.cs: 2
- source/container-apps/web/projects/web-spa/features/application/agent/web-mcp-dispatcher.cs: 2
- source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.agent-page-facts.cs: 2
- source/foundation/foundation-contracts/services/http-api-service.cs: 2
- source/libraries/timewarp-identity/settings/entra-tenant-ids.cs: 2
- one each: FeedbackAdminListPage.razor, PrincipalsPage.razor, agent-argument-text.cs, agent-navigate.cs, ask-tag-payload.cs, page-agent-route.cs, web-mcp-discovery-catalog.cs, FormPrefillScope.razor, ServicesPage.razor, feedback-state.agent-page-facts.cs, credentials-state.agent-page-facts.cs, ask-tag-js-module.cs, client-data.cs, passkey-provider-names.cs, webauthn-authentication.cs, webauthn-registration.cs

Task 654 moves the timewarp-identity JSON call sites (entra-tenant-ids, client-data, passkey-provider-names, the two WebAuthn BuildOptionsJson methods) onto source-generated JsonSerializerContext metadata. Re-count after that change and do not fix those sites again.

ILLink with no source path in this repo: 240. IL2026 108, IL2075 83, IL2070 38, IL2067 11. The member namespaces are protobuf-net (ProtoBuf.Serializers, ProtoBuf.Meta, ProtoBuf.Compiler, ProtoBuf.Grpc), System.ServiceModel, Blazored.LocalStorage, Blazored.SessionStorage, FluentValidation.AssemblyScanner, and Microsoft.AspNetCore.Components.AI. Some TimeWarp.Architecture members are reported by type name without a path; the source-path list above is the repo set.

## Propagation

likely

## Checklist

- [ ] Re-run the diagnostic publish after task 654 and record the new counts. Drop the identity JSON sites that 654 moved to source generation.
- [ ] Fix the remaining warnings whose source path is in this repo, or name the call and why it stays.
- [ ] For each package member the trimmer still reports, fix the call site in this repo that reaches it, or record that package member as a residual with the member name. Do not silence the seven ids at the root.

## Notes

The Blazor SDK switch stays on for ordinary publishes. This task does not add a supported platform and does not turn WebAssembly warnings into errors until the hits above are gone or explicitly residual.
