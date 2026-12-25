# Architecture: observed and intended

Snapshot: 030c91b60. Written by claude-opus-5-6 / 2b983df6-b8b7-4e04-bbc5-7dfce6f0c204.

This file holds step 2 only. It has no findings and no finding IDs. Edges were extracted from the
manifests with XML comments removed; each is cited by file and line below. Nothing was built or run.

## Observed diagram

Arrows point from the referencing project to the referenced one. Solid arrows are compile references.
Dashed arrows are analyzer, metadata-only, build-order, or linked-source edges.
Two edges repeat too often to draw: every project under `source/`, `tests/`, and `tools/` that sets
`EnableConventionAnalyzers` gets the convention analyzers (`Directory.Build.props:156`), and test projects
are listed only in the table.

```mermaid
flowchart TD
  subgraph platform_analyzers["Platform: analyzers"]
    timewarp_architecture_analyzers["timewarp-architecture-analyzers"]
    timewarp_architecture_attributes["timewarp-architecture-attributes"]
    timewarp_architecture_convention_analyzers["timewarp-architecture-convention-analyzers"]
    foundation_contracts_generators["foundation-contracts-generators"]
  end
  subgraph platform_foundation["Platform: foundation and libraries"]
    foundation_contracts["foundation-contracts"]
    foundation_domain["foundation-domain"]
    foundation_application["foundation-application"]
    foundation_infrastructure["foundation-infrastructure"]
    foundation_server["foundation-server"]
    timewarp_modules["timewarp-modules"]
    timewarp_identity["timewarp-identity"]
    timewarp_402["timewarp-402"]
  end
  subgraph api["Api"]
    api_contracts["api-contracts"]
    api_domain["api-domain"]
    api_application["api-application"]
    api_infrastructure["api-infrastructure"]
    api_server["api-server"]
  end
  subgraph grpc["Grpc"]
    grpc_contracts["grpc-contracts"]
    grpc_domain["grpc-domain"]
    grpc_application["grpc-application"]
    grpc_infrastructure["grpc-infrastructure"]
    grpc_server["grpc-server"]
  end
  subgraph web["Web"]
    web_ids["web-ids"]
    web_contracts["web-contracts"]
    web_domain["web-domain"]
    web_application["web-application"]
    web_infrastructure["web-infrastructure"]
    web_server["web-server"]
    web_spa["web-spa"]
    dev_tools_host["dev-tools-host"]
  end
  subgraph hosts["Hosts"]
    aspire_app_host["aspire-app-host"]
    aspire_service_defaults["aspire-service-defaults"]
    yarp["yarp"]
  end
  timewarp_architecture_analyzers --> timewarp_architecture_attributes
  api_application --> foundation_application
  api_application --> timewarp_modules
  api_application --> api_contracts
  api_application --> api_domain
  api_application --> timewarp_identity
  api_contracts --> foundation_contracts
  api_contracts --> timewarp_architecture_attributes
  api_contracts --> timewarp_identity
  api_contracts -.-> foundation_contracts_generators
  api_infrastructure --> foundation_infrastructure
  api_infrastructure --> api_application
  api_infrastructure --> timewarp_identity
  api_server --> foundation_server
  api_server --> aspire_service_defaults
  api_server --> api_infrastructure
  api_server --> api_contracts
  api_server -.-> timewarp_architecture_analyzers
  api_server --> timewarp_architecture_attributes
  aspire_app_host --> foundation_contracts
  aspire_app_host -.-> web_contracts
  aspire_app_host -.-> api_contracts
  aspire_app_host -.-> timewarp_architecture_analyzers
  aspire_service_defaults --> foundation_contracts
  grpc_application --> foundation_application
  grpc_application --> grpc_contracts
  grpc_application --> grpc_domain
  grpc_contracts --> foundation_contracts
  grpc_domain --> foundation_domain
  grpc_infrastructure --> foundation_infrastructure
  grpc_infrastructure --> grpc_application
  grpc_server --> foundation_server
  grpc_server --> aspire_service_defaults
  grpc_server --> grpc_infrastructure
  web_application --> foundation_application
  web_application --> web_contracts
  web_application --> web_domain
  web_application --> timewarp_identity
  web_application --> timewarp_402
  web_contracts --> foundation_contracts
  web_contracts --> timewarp_architecture_attributes
  web_contracts -.-> foundation_contracts_generators
  web_contracts --> timewarp_identity
  web_contracts --> web_ids
  web_domain --> foundation_domain
  web_domain --> timewarp_architecture_attributes
  web_domain -.-> timewarp_architecture_analyzers
  web_domain --> web_ids
  web_domain --> timewarp_identity
  web_ids -.-> timewarp_architecture_analyzers
  web_infrastructure --> foundation_infrastructure
  web_infrastructure --> web_application
  web_infrastructure --> timewarp_identity
  web_infrastructure -.-> timewarp_architecture_analyzers
  web_server --> foundation_server
  web_server --> aspire_service_defaults
  web_server --> web_infrastructure
  web_server --> web_contracts
  web_server --> web_spa
  web_server -.-> timewarp_architecture_analyzers
  web_server --> timewarp_architecture_attributes
  web_spa -.-> timewarp_architecture_analyzers
  web_spa --> api_contracts
  web_spa --> grpc_contracts
  web_spa --> web_contracts
  yarp --> foundation_server
  yarp --> aspire_service_defaults
  yarp -.-> web_contracts
  yarp -.-> api_contracts
  yarp -.-> timewarp_architecture_analyzers
  foundation_application --> foundation_contracts
  foundation_application --> foundation_domain
  foundation_application --> timewarp_modules
  foundation_contracts -.-> foundation_contracts_generators
  foundation_infrastructure --> foundation_application
  foundation_server --> foundation_infrastructure
  timewarp_402 --> timewarp_identity
  timewarp_identity -.-> timewarp_architecture_analyzers
  timewarp_identity --> foundation_domain
  timewarp_identity --> timewarp_architecture_attributes
  timewarp_identity -. "copies domain-profile-model.cs" .-> web
  web_server -. "links constants.cs" .-> aspire_app_host
  aspire_app_host -. "path only, no reference" .-> web_server
```

Result: the project graph has no cycle (depth-first search over every edge in the two tables below).

## Observed source edges

| From | To | Kind | Cited at |
|------|----|------|----------|
| timewarp-architecture-analyzers | timewarp-architecture-attributes | compile | `source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj:26` |
| api-application | foundation-application | compile | `source/container-apps/api/projects/api-application/api-application.csproj:8` |
| api-application | timewarp-modules | compile | `source/container-apps/api/projects/api-application/api-application.csproj:10` |
| api-application | api-contracts | compile | `source/container-apps/api/projects/api-application/api-application.csproj:12` |
| api-application | api-domain | compile | `source/container-apps/api/projects/api-application/api-application.csproj:13` |
| api-application | timewarp-identity | compile | `source/container-apps/api/projects/api-application/api-application.csproj:18` |
| api-contracts | foundation-contracts | compile | `source/container-apps/api/projects/api-contracts/api-contracts.csproj:20` |
| api-contracts | timewarp-architecture-attributes | compile | `source/container-apps/api/projects/api-contracts/api-contracts.csproj:22` |
| api-contracts | timewarp-identity | compile | `source/container-apps/api/projects/api-contracts/api-contracts.csproj:27` |
| api-contracts | foundation-contracts-generators | analyzer | `source/container-apps/api/projects/api-contracts/api-contracts.csproj:46` |
| api-infrastructure | foundation-infrastructure | compile | `source/container-apps/api/projects/api-infrastructure/api-infrastructure.csproj:4` |
| api-infrastructure | api-application | compile | `source/container-apps/api/projects/api-infrastructure/api-infrastructure.csproj:6` |
| api-infrastructure | timewarp-identity | compile | `source/container-apps/api/projects/api-infrastructure/api-infrastructure.csproj:8` |
| api-server | foundation-server | compile | `source/container-apps/api/projects/api-server/api-server.csproj:29` |
| api-server | aspire-service-defaults | compile | `source/container-apps/api/projects/api-server/api-server.csproj:31` |
| api-server | api-infrastructure | compile | `source/container-apps/api/projects/api-server/api-server.csproj:32` |
| api-server | api-contracts | compile | `source/container-apps/api/projects/api-server/api-server.csproj:33` |
| api-server | timewarp-architecture-analyzers | analyzer | `source/container-apps/api/projects/api-server/api-server.csproj:35` |
| api-server | timewarp-architecture-attributes | compile | `source/container-apps/api/projects/api-server/api-server.csproj:41` |
| aspire-app-host | foundation-contracts | compile | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:77` |
| aspire-app-host | web-contracts | metadata only | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:85` |
| aspire-app-host | api-contracts | metadata only | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:93` |
| aspire-app-host | timewarp-architecture-analyzers | analyzer | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:104` |
| aspire-service-defaults | foundation-contracts | compile | `source/container-apps/aspire/projects/aspire-service-defaults/aspire-service-defaults.csproj:8` |
| grpc-application | foundation-application | compile | `source/container-apps/grpc/projects/grpc-application/grpc-application.csproj:4` |
| grpc-application | grpc-contracts | compile | `source/container-apps/grpc/projects/grpc-application/grpc-application.csproj:6` |
| grpc-application | grpc-domain | compile | `source/container-apps/grpc/projects/grpc-application/grpc-application.csproj:7` |
| grpc-contracts | foundation-contracts | compile | `source/container-apps/grpc/projects/grpc-contracts/grpc-contracts.csproj:10` |
| grpc-domain | foundation-domain | compile | `source/container-apps/grpc/projects/grpc-domain/grpc-domain.csproj:4` |
| grpc-infrastructure | foundation-infrastructure | compile | `source/container-apps/grpc/projects/grpc-infrastructure/grpc-infrastructure.csproj:4` |
| grpc-infrastructure | grpc-application | compile | `source/container-apps/grpc/projects/grpc-infrastructure/grpc-infrastructure.csproj:6` |
| grpc-server | foundation-server | compile | `source/container-apps/grpc/projects/grpc-server/grpc-server.csproj:27` |
| grpc-server | aspire-service-defaults | compile | `source/container-apps/grpc/projects/grpc-server/grpc-server.csproj:29` |
| grpc-server | grpc-infrastructure | compile | `source/container-apps/grpc/projects/grpc-server/grpc-server.csproj:30` |
| web-application | foundation-application | compile | `source/container-apps/web/projects/web-application/web-application.csproj:23` |
| web-application | web-contracts | compile | `source/container-apps/web/projects/web-application/web-application.csproj:25` |
| web-application | web-domain | compile | `source/container-apps/web/projects/web-application/web-application.csproj:26` |
| web-application | timewarp-identity | compile | `source/container-apps/web/projects/web-application/web-application.csproj:32` |
| web-application | timewarp-402 | compile | `source/container-apps/web/projects/web-application/web-application.csproj:38` |
| web-contracts | foundation-contracts | compile | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:36` |
| web-contracts | timewarp-architecture-attributes | compile | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:38` |
| web-contracts | foundation-contracts-generators | analyzer | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:55` |
| web-contracts | timewarp-identity | compile | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:64` |
| web-contracts | web-ids | compile | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:70` |
| web-domain | foundation-domain | compile | `source/container-apps/web/projects/web-domain/web-domain.csproj:25` |
| web-domain | timewarp-architecture-attributes | compile | `source/container-apps/web/projects/web-domain/web-domain.csproj:28` |
| web-domain | timewarp-architecture-analyzers | analyzer | `source/container-apps/web/projects/web-domain/web-domain.csproj:37` |
| web-domain | web-ids | compile | `source/container-apps/web/projects/web-domain/web-domain.csproj:53` |
| web-domain | timewarp-identity | compile | `source/container-apps/web/projects/web-domain/web-domain.csproj:58` |
| web-ids | timewarp-architecture-analyzers | analyzer | `source/container-apps/web/projects/web-ids/web-ids.csproj:10` |
| web-infrastructure | foundation-infrastructure | compile | `source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:46` |
| web-infrastructure | web-application | compile | `source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:48` |
| web-infrastructure | timewarp-identity | compile | `source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:54` |
| web-infrastructure | timewarp-architecture-analyzers | analyzer | `source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:62` |
| web-server | foundation-server | compile | `source/container-apps/web/projects/web-server/web-server.csproj:77` |
| web-server | aspire-service-defaults | compile | `source/container-apps/web/projects/web-server/web-server.csproj:79` |
| web-server | web-infrastructure | compile | `source/container-apps/web/projects/web-server/web-server.csproj:80` |
| web-server | web-contracts | compile | `source/container-apps/web/projects/web-server/web-server.csproj:81` |
| web-server | web-spa | compile | `source/container-apps/web/projects/web-server/web-server.csproj:82` |
| web-server | timewarp-architecture-analyzers | analyzer | `source/container-apps/web/projects/web-server/web-server.csproj:84` |
| web-server | timewarp-architecture-attributes | compile | `source/container-apps/web/projects/web-server/web-server.csproj:90` |
| web-spa | timewarp-architecture-analyzers | analyzer | `source/container-apps/web/projects/web-spa/web-spa.csproj:100` |
| web-spa | api-contracts | compile | `source/container-apps/web/projects/web-spa/web-spa.csproj:107` |
| web-spa | grpc-contracts | compile | `source/container-apps/web/projects/web-spa/web-spa.csproj:110` |
| web-spa | web-contracts | compile | `source/container-apps/web/projects/web-spa/web-spa.csproj:112` |
| yarp | foundation-server | compile | `source/container-apps/yarp/yarp.csproj:39` |
| yarp | aspire-service-defaults | compile | `source/container-apps/yarp/yarp.csproj:41` |
| yarp | web-contracts | metadata only | `source/container-apps/yarp/yarp.csproj:45` |
| yarp | api-contracts | metadata only | `source/container-apps/yarp/yarp.csproj:51` |
| yarp | timewarp-architecture-analyzers | analyzer | `source/container-apps/yarp/yarp.csproj:61` |
| foundation-application | foundation-contracts | compile | `source/foundation/foundation-application/foundation-application.csproj:14` |
| foundation-application | foundation-domain | compile | `source/foundation/foundation-application/foundation-application.csproj:15` |
| foundation-application | timewarp-modules | compile | `source/foundation/foundation-application/foundation-application.csproj:16` |
| foundation-contracts | foundation-contracts-generators | build order only | `source/foundation/foundation-contracts/foundation-contracts.csproj:26` |
| foundation-infrastructure | foundation-application | compile | `source/foundation/foundation-infrastructure/foundation-infrastructure.csproj:12` |
| foundation-server | foundation-infrastructure | compile | `source/foundation/foundation-server/foundation-server.csproj:20` |
| timewarp-402 | timewarp-identity | compile | `source/libraries/timewarp-402/timewarp-402.csproj:17` |
| timewarp-identity | timewarp-architecture-analyzers | analyzer | `source/libraries/timewarp-identity/timewarp-identity.csproj:58` |
| timewarp-identity | foundation-domain | compile | `source/libraries/timewarp-identity/timewarp-identity.csproj:81` |
| timewarp-identity | timewarp-architecture-attributes | compile | `source/libraries/timewarp-identity/timewarp-identity.csproj:87` |

Edges to `foundation-*`, `timewarp-modules`, `timewarp-identity`, `timewarp-402`, and the analyzer projects
switch to the matching NuGet package when `UseFoundationPackages`, `UseIdentityPackages`, `UseX402Packages`, or
`UseAnalyzerPackages` is `true`. A generated app always runs in package mode, because the template leaves that
source out (`Directory.Build.props:9`, `.template.config/template.json` excludes).

### Edges the ProjectReference graph does not show

| From | To | How | Cited at |
|------|----|-----|----------|
| timewarp-identity (packable) | web app source `platform/domain-model/domain-profile-model.cs` | target `CompileDomainProfile` copies the file, rewrites its namespace, compiles it | `source/libraries/timewarp-identity/timewarp-identity.csproj:38-50` |
| web-server | aspire-app-host `constants.cs` | linked source file | `source/container-apps/web/projects/web-server/web-server.csproj:109` |
| timewarp-architecture-analyzers | `source/analyzers/shared/` | 3 linked files | `source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj:32-34` |
| timewarp-architecture-convention-analyzers | `source/analyzers/shared/` | 4 linked files | `source/analyzers/timewarp-architecture-convention-analyzers/timewarp-architecture-convention-analyzers.csproj:24-27` |
| foundation-contracts-generators | `source/analyzers/shared/` | 2 linked files | `source/foundation/foundation-contracts-generators/foundation-contracts-generators.csproj:28-29` |
| foundation-contracts (package) | foundation-contracts-generators | packs the generator DLL from its `bin` folder | `source/foundation/foundation-contracts/foundation-contracts.csproj:28` |
| dev-cli | `tests/common/timewarp-testing/in-proc-test-ports.cs` | linked source file | `tools/dev-cli/Directory.Build.props:69` |
| web, api, grpc layer projects | `features/` and `platform/` trees | glob by filename suffix | `source/container-apps/{web,api,grpc}/msbuild/feature-filename-grammar.g.props` |
| aspire-app-host | api-server, grpc-server, web-server, yarp, dev-tools-host | by project path, no reference | `source/container-apps/aspire/projects/aspire-app-host/constants.cs` Design region |

The model file compiles into two projects: `-model.cs` goes to both web-domain and web-infrastructure.

### Internals access

| From | Visible to | Cited at |
|------|------------|----------|
| api-server | api-server-integration-tests | `source/container-apps/api/projects/api-server/api-server.csproj:49` |
| aspire-app-host | api-server-integration-tests | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:115` |
| aspire-app-host | web-spa-integration-tests | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:116` |
| web-contracts | Web.Spa | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:17` |
| web-contracts | web-spa-integration-tests | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:18` |
| web-contracts | web-server | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:19` |
| web-contracts | web-server-integration-tests | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:20` |
| web-domain | web-domain-tests | `source/container-apps/web/projects/web-domain/web-domain.csproj:12` |
| web-server | web-server-integration-tests | `source/container-apps/web/projects/web-server/web-server.csproj:98` |
| web-spa | web-spa-integration-tests | `source/container-apps/web/projects/web-spa/web-spa.csproj:133` |
| web-spa | web-spa-playwright-tests | `source/container-apps/web/projects/web-spa/web-spa.csproj:134` |
| web-spa | web-server-integration-tests | `source/container-apps/web/projects/web-spa/web-spa.csproj:135` |
| web-spa | api-server-integration-tests | `source/container-apps/web/projects/web-spa/web-spa.csproj:136` |
| web-spa | timewarp-testing | `source/container-apps/web/projects/web-spa/web-spa.csproj:137` |
| timewarp-identity | web-infrastructure | `source/libraries/timewarp-identity/timewarp-identity.csproj:114` |
| timewarp-identity | web-infrastructure-tests | `source/libraries/timewarp-identity/timewarp-identity.csproj:115` |
| timewarp-identity | timewarp-identity-tests | `source/libraries/timewarp-identity/timewarp-identity.csproj:116` |
| timewarp-architecture-convention-analyzers | timewarp-architecture-analyzers-tests | `source/analyzers/timewarp-architecture-convention-analyzers/global-usings.cs:21` |

### Sibling packages (TimeWarp packages this organization publishes)

The dual-mode package twins of the project edges above are left out of this table.

| Project | Package | Cited at |
|---------|---------|----------|
| timewarp-architecture-analyzers | TimeWarp.Ramani.Classes.Generators.Sources | `source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj:20` |
| api-application | TimeWarp.Mediator | `source/container-apps/api/projects/api-application/api-application.csproj:4` |
| api-contracts | TimeWarp.Mediator | `source/container-apps/api/projects/api-contracts/api-contracts.csproj:14` |
| api-server | TimeWarp.Mediator | `source/container-apps/api/projects/api-server/api-server.csproj:24` |
| api-server | TimeWarp.Mediator.Generators | `source/container-apps/api/projects/api-server/api-server.csproj:25` |
| aspire-app-host | TimeWarp.DevTools.Hosting | `source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj:53` |
| dev-tools-host | TimeWarp.DevTools.Shell | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:18` |
| dev-tools-host | TimeWarp.DevTools.State | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:19` |
| dev-tools-host | TimeWarp.DevTools.RepoExplorer | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:20` |
| dev-tools-host | TimeWarp.DevTools.Diagrams | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:21` |
| dev-tools-host | TimeWarp.Muundo.DevTools | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:22` |
| dev-tools-host | TimeWarp.Ramani.DevTools | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:23` |
| dev-tools-host | TimeWarp.Mediator | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:26` |
| dev-tools-host | TimeWarp.Mediator.Generators | `source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj:27` |
| web-application | TimeWarp.Multiavatar | `source/container-apps/web/projects/web-application/web-application.csproj:16` |
| web-application | TimeWarp.Mediator | `source/container-apps/web/projects/web-application/web-application.csproj:17` |
| web-application | TimeWarp.Mediator.Generators | `source/container-apps/web/projects/web-application/web-application.csproj:18` |
| web-contracts | TimeWarp.Mediator | `source/container-apps/web/projects/web-contracts/web-contracts.csproj:26` |
| web-domain | TimeWarp.Ramani.Classes | `source/container-apps/web/projects/web-domain/web-domain.csproj:21` |
| web-infrastructure | TimeWarp.Ramani.Classes | `source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:27` |
| web-server | TimeWarp.Mediator | `source/container-apps/web/projects/web-server/web-server.csproj:40` |
| web-server | TimeWarp.State.DevTools.Export | `source/container-apps/web/projects/web-server/web-server.csproj:68` |
| web-spa | TimeWarp.Components | `source/container-apps/web/projects/web-spa/web-spa.csproj:51` |
| web-spa | TimeWarp.State | `source/container-apps/web/projects/web-spa/web-spa.csproj:76` |
| web-spa | TimeWarp.State.Blazor | `source/container-apps/web/projects/web-spa/web-spa.csproj:80` |
| web-spa | TimeWarp.State.Plus | `source/container-apps/web/projects/web-spa/web-spa.csproj:81` |
| web-spa | TimeWarp.State.Telemetry | `source/container-apps/web/projects/web-spa/web-spa.csproj:84` |
| web-spa | TimeWarp.State.DevTools.Wasm | `source/container-apps/web/projects/web-spa/web-spa.csproj:88` |
| web-spa | TimeWarp.Mediator.Generators | `source/container-apps/web/projects/web-spa/web-spa.csproj:89` |
| web-spa | TimeWarp.Mediator | `source/container-apps/web/projects/web-spa/web-spa.csproj:90` |
| web-spa | Timewarp.OptionsValidation | `source/container-apps/web/projects/web-spa/web-spa.csproj:91` |
| web-spa | timewarp-heroicons | `source/container-apps/web/projects/web-spa/web-spa.csproj:93` |
| web-spa | timewarp-simple-icons | `source/container-apps/web/projects/web-spa/web-spa.csproj:94` |
| foundation-contracts | TimeWarp.Contracts | `source/foundation/foundation-contracts/foundation-contracts.csproj:8` |
| foundation-contracts | TimeWarp.Mediator | `source/foundation/foundation-contracts/foundation-contracts.csproj:15` |
| foundation-infrastructure | Timewarp.OptionsValidation | `source/foundation/foundation-infrastructure/foundation-infrastructure.csproj:9` |
| foundation-server | TimeWarp.Mediator | `source/foundation/foundation-server/foundation-server.csproj:14` |
| timewarp-identity | TimeWarp.Ramani.Classes | `source/libraries/timewarp-identity/timewarp-identity.csproj:26` |

The root `Directory.Build.props` also gives every project `TimeWarp.SourceGenerators` (line 135) and
`TimeWarp.Build.Tasks` (line 184). `tools/dev-cli/Directory.Build.props` adds Nuru, Nuru.DevCli, Amuru,
Amuru.Tools, and Terminal.

### Observed test edges

| From | To | Kind | Cited at |
|------|----|------|----------|
| timewarp-architecture-analyzers-tests | timewarp-architecture-analyzers | compile | `tests/analyzers/timewarp-architecture-analyzers-tests/timewarp-architecture-analyzers-tests.csproj:19` |
| timewarp-architecture-analyzers-tests | timewarp-architecture-convention-analyzers | compile | `tests/analyzers/timewarp-architecture-analyzers-tests/timewarp-architecture-analyzers-tests.csproj:20` |
| timewarp-architecture-sourcegenerator-tests | timewarp-architecture-analyzers | compile | `tests/analyzers/timewarp-architecture-sourcegenerator-tests/timewarp-architecture-sourcegenerator-tests.csproj:25` |
| timewarp-architecture-sourcegenerator-tests | timewarp-architecture-attributes | compile | `tests/analyzers/timewarp-architecture-sourcegenerator-tests/timewarp-architecture-sourcegenerator-tests.csproj:28` |
| timewarp-architecture-sourcegenerator-tests | foundation-contracts-generators | compile | `tests/analyzers/timewarp-architecture-sourcegenerator-tests/timewarp-architecture-sourcegenerator-tests.csproj:29` |
| timewarp-testing-tests | api-contracts | compile | `tests/common/timewarp-testing-tests/timewarp-testing-tests.csproj:28` |
| timewarp-testing-tests | timewarp-testing | compile | `tests/common/timewarp-testing-tests/timewarp-testing-tests.csproj:29` |
| timewarp-testing | timewarp-identity | compile | `tests/common/timewarp-testing/timewarp-testing.csproj:22` |
| timewarp-testing | api-server | compile | `tests/common/timewarp-testing/timewarp-testing.csproj:25` |
| timewarp-testing | web-server | compile | `tests/common/timewarp-testing/timewarp-testing.csproj:28` |
| timewarp-testing | yarp | compile | `tests/common/timewarp-testing/timewarp-testing.csproj:31` |
| api-jaribu-tests | api-contracts | compile | `tests/container-apps/api/api-jaribu-tests/api-jaribu-tests.csproj:39` |
| api-jaribu-tests | timewarp-testing | compile | `tests/container-apps/api/api-jaribu-tests/api-jaribu-tests.csproj:40` |
| api-server-integration-tests | aspire-app-host | compile | `tests/container-apps/api/api-server-integration-tests/api-server-integration-tests.csproj:18` |
| aspire-tests | aspire-app-host | compile | `tests/container-apps/aspire/aspire-tests/aspire-tests.csproj:25` |
| aspire-tests | aspire-service-defaults | compile | `tests/container-apps/aspire/aspire-tests/aspire-tests.csproj:26` |
| web-contracts-tests | web-contracts | compile | `tests/container-apps/web/web-contracts-tests/web-contracts-tests.csproj:24` |
| web-domain-tests | web-domain | compile | `tests/container-apps/web/web-domain-tests/web-domain-tests.csproj:22` |
| web-infrastructure-tests | web-infrastructure | compile | `tests/container-apps/web/web-infrastructure-tests/web-infrastructure-tests.csproj:21` |
| web-infrastructure-tests | timewarp-testing | compile | `tests/container-apps/web/web-infrastructure-tests/web-infrastructure-tests.csproj:25` |
| web-jaribu-tests | web-contracts | compile | `tests/container-apps/web/web-jaribu-tests/web-jaribu-tests.csproj:44` |
| web-jaribu-tests | web-application | compile | `tests/container-apps/web/web-jaribu-tests/web-jaribu-tests.csproj:45` |
| web-jaribu-tests | timewarp-testing | compile | `tests/container-apps/web/web-jaribu-tests/web-jaribu-tests.csproj:46` |
| web-jaribu-tests | timewarp-402 | compile | `tests/container-apps/web/web-jaribu-tests/web-jaribu-tests.csproj:50` |
| web-server-integration-tests | web-contracts | compile | `tests/container-apps/web/web-server-integration-tests/web-server-integration-tests.csproj:31` |
| web-server-integration-tests | web-server | compile | `tests/container-apps/web/web-server-integration-tests/web-server-integration-tests.csproj:32` |
| web-server-integration-tests | timewarp-testing | compile | `tests/container-apps/web/web-server-integration-tests/web-server-integration-tests.csproj:33` |
| web-server-integration-tests | foundation-server | compile | `tests/container-apps/web/web-server-integration-tests/web-server-integration-tests.csproj:34` |
| web-spa-integration-tests | web-spa | compile | `tests/container-apps/web/web-spa-integration-tests/web-spa-integration-tests.csproj:38` |
| web-spa-integration-tests | web-server | compile | `tests/container-apps/web/web-spa-integration-tests/web-spa-integration-tests.csproj:39` |
| web-spa-integration-tests | aspire-app-host | compile | `tests/container-apps/web/web-spa-integration-tests/web-spa-integration-tests.csproj:40` |
| web-spa-integration-tests | timewarp-testing | compile | `tests/container-apps/web/web-spa-integration-tests/web-spa-integration-tests.csproj:41` |
| web-spa-playwright-tests | web-contracts | compile | `tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj:22` |
| web-spa-playwright-tests | web-spa | compile | `tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj:23` |
| web-spa-playwright-tests | web-server | compile | `tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj:24` |
| web-spa-playwright-tests | timewarp-testing | compile | `tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj:25` |
| yarp-integration-tests | timewarp-testing | compile | `tests/container-apps/yarp/yarp-integration-tests/yarp-integration-tests.csproj:21` |
| foundation-application-tests | foundation-application | compile | `tests/foundation/foundation-application-tests/foundation-application-tests.csproj:20` |
| foundation-contracts-tests | foundation-contracts | compile | `tests/foundation/foundation-contracts-tests/foundation-contracts-tests.csproj:19` |
| foundation-domain-tests | foundation-domain | compile | `tests/foundation/foundation-domain-tests/foundation-domain-tests.csproj:19` |
| foundation-domain-tests | timewarp-architecture-analyzers | analyzer | `tests/foundation/foundation-domain-tests/foundation-domain-tests.csproj:22` |
| foundation-infrastructure-tests | foundation-infrastructure | compile | `tests/foundation/foundation-infrastructure-tests/foundation-infrastructure-tests.csproj:21` |
| foundation-infrastructure-tests | timewarp-architecture-analyzers | analyzer | `tests/foundation/foundation-infrastructure-tests/foundation-infrastructure-tests.csproj:24` |
| foundation-infrastructure-tests | timewarp-architecture-attributes | compile | `tests/foundation/foundation-infrastructure-tests/foundation-infrastructure-tests.csproj:31` |
| timewarp-402-tests | timewarp-402 | compile | `tests/libraries/timewarp-402-tests/timewarp-402-tests.csproj:13` |
| timewarp-identity-tests | timewarp-identity | compile | `tests/libraries/timewarp-identity-tests/timewarp-identity-tests.csproj:18` |
| timewarp-identity-tests | timewarp-testing | compile | `tests/libraries/timewarp-identity-tests/timewarp-identity-tests.csproj:22` |
| agent-identity-cli-tests | timewarp-identity | compile | `tests/tools/agent-identity-cli-tests/agent-identity-cli-tests.csproj:21` |

Co-located runfiles (`*-tests.cs` under `source/container-apps`) name their projects with `#:project`. They use
web-contracts, web-application, api-contracts, api-application, timewarp-402, and timewarp-testing.
`dev-cli-tests` and `agent-identity-cli-tests` link CLI source files instead of referencing a project.

## Intended constraints

The strongest intent source is an executable one: `tests/architecture/architecture-conformance-tests` holds a
Ramani package model as an allow-list, and `SolutionConformance.Check` refuses any edge it does not name.
It runs in the CI fast group (`tools/dev-cli/services/test-groups.cs`, `GroupsOf`: every test project outside
`tests/container-apps/`). "Model" below means
`tests/architecture/architecture-conformance-tests/architecture-package-model.cs`.

| # | Rule, in checkable form | Intent source | Check | Holds today |
|---|--------------------------|---------------|-------|-------------|
| C1 | Any project edge the model does not name is refused | Model `AllowedEdges`, lines 142-269 | existing (PK010, CI fast) | yes |
| C2 | `*-contracts` must not reference its `*-domain` | Model `Refusals` | existing | yes |
| C3 | web-ids references only the `[TypedId]` generator | Model `Refusals`; comment in `web-ids.csproj` | existing | yes |
| C4 | aspire-app-host references no server project | Model `Refusals`; `aspire-app-host.csproj` comment before the reference block | existing | yes |
| C5 | Only web-server references `Microsoft.Extensions.AI.OpenAI` | Model `Refusals`; `web-server.csproj:69` comment | existing for web-spa, web-application, web-infrastructure, web-contracts | yes |
| C6 | A product slice must not use another product slice in the same assembly, unless marked `[CrossSliceReference(type, reason)]` | `slice-isolation-analyzer.cs` Design region | existing (TWA0009) | not checked here |
| C7 | Every `.cs` in `features/` and `platform/` ends in one registered layer suffix | `source/container-apps/web/msbuild/feature-membership.targets` | existing (build error, TWA0015, TWA0016) | not checked here |
| C8 | timewarp-identity takes foundation-domain only, and stays EF-free | `timewarp-identity.csproj` comments at lines 77-80 and 111-112 | project edges existing (C1); no package rule for EF | yes, from the manifest |
| C9 | The TimeWarp.Identity package passes no Ramani dependency to consumers | `timewarp-identity.csproj:22-26` | existing in part (`tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`, named by that comment; test not read) | yes, from the manifest |
| C10 | Every routed contract has a server endpoint and an auth posture | convention analyzers TWA0006, TWA0013, TWA0014, TWA0020, TWA0024 | existing | not checked here |
| C11 | Ingress prefixes come from web-contracts routes and match the golden | `ingress-route-prefix-generator.cs`; `goldens/ingress` | existing (TWA0017-0019, CI diff) | not checked here |

"Holds today" for C1 to C5 comes from comparing the extracted edges with the model text. The test itself was
not run.

### Comparison of observed and intended

- **Forbidden edges:** none. Every observed project edge of a bound project is in `AllowedEdges`, or is the
  convention-analyzer edge the model adds to every package. Every allowed project edge is still in use.
- **Cycles:** none among project references.
- **Transitive leaks:** none found in the manifests. The only private references in packable projects are
  Ramani (used by `internal` model classes), Roslyn, and the generators. Public signatures were not
  compared with package dependencies member by member; the owning boundary does that.
- **Outside the model:** 4 of the 60 project files are not bound: `timewarp-testing-tests`, `api-jaribu-tests`,
  `web-jaribu-tests`, and `timewarp-architecture-template`. The Design region of
  `architecture-conformance-tests.cs` lists the first three and the template solution as deliberate. The dev CLI
  and agent-identity CLI are runfiles and are not in the solution.
- **Blind spot:** the model reads project and package references. It cannot see the linked-source edges listed
  above. Two of them cross a layer: timewarp-identity compiles a web app file, and web-server compiles an
  AppHost file. Each has a stated reason in its csproj or Design region.

### Evidence gaps

| # | Question | Sources checked | Where a rule would live |
|---|----------|-----------------|-------------------------|
| G1 | Which direction is intended between layers (application to contracts and domain, infrastructure to application, server to infrastructure)? The model allows today's edges with basis `LayerQuestion`, which records an unanswered question | Model line 48; task 589 Notes Q1 | the model: replace the basis with a rule and add refusals for the reverse edges |
| G2 | Is host wiring (servers to aspire-service-defaults, web-server to web-spa) intended? | Model `HostQuestion`; task 589 Q2 | the model |
| G3 | What may a test project reference? | Model `TestsQuestion`; task 589 Q3 | the model |
| G4 | May api, grpc, and web reach each other only through contracts? | task 589 Q5 | the model (`IsolateChildren`) |
| G5 | May a library compile app source, or a server compile AppHost source? No rule covers linked files | the model; both csproj files | a `ganda repo audit` check or a test over `Compile Include` paths (proposed) |

A gap is not a violation. Reverse edges in G1 are refused today anyway, because the model is an allow-list;
what is missing is a stated rule rather than a check.

### Documentation compared last

- `.agent/workspace/dependency-graph.md` describes projects that do not exist in this snapshot
  (`Common.Contracts`, `TimeWarp.Automation`, `Source/Common/...`). It was last changed on 2026-03-11
  (1135bd4c9). This is a drift lead for boundary `template`.
- `AGENTS.md` was used only to locate files. Its claims are checked by boundary `template`.

Status: complete
