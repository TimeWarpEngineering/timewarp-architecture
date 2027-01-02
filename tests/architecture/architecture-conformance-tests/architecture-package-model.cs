#region Purpose
// The package model for timewarp-architecture.slnx: which project may reference which project.
#endregion

#region Design
// One package per project the solution lists, bound to its assembly name. That is the project file
// name, except for the projects listed in AssemblyNameOverrides. Parents mirror the
// solution folders: Foundation, Libraries, Analyzers, ContainerApps (Api, Grpc, Web, Aspire, Yarp),
// and Tests. ThirdParty holds the one NuGet id a documented rule names.
//
// A Ramani package model is an allow-list: an edge no Depends names is refused (PK010). Every
// allowed edge carries its basis. A basis is a documented rule, or a question in task 589's Notes
// where the docs are silent; that edge is allowed as the code has it today. Refusals lists the
// edges a documented rule refuses, with the source. None of them is allowed, and a test checks
// that the built model refuses each one.
//
// Project level only. Slice isolation inside a project is a namespace rule that TWA0009 already
// enforces, so no namespace is bound here. Namespaces and NuGet ids other than ThirdParty stay
// unclaimed, and the check reports those as warnings.
//
// Every project gets a Depends on the convention analyzers: the root Directory.Build.props attaches
// that project as an analyzer to every project.
//
// WebDevToolsHost (dev-tools-host, task 595) is the app's run-mode TimeWarp DevTools host. It has
// no ProjectReference: the shell and the mediator come from NuGet, and the AppHost adds it by path.
// So the convention analyzers edge is its only allowed edge.
#endregion

namespace TimeWarp.Architecture.Conformance;

internal static class ArchitecturePackageModel
{
  internal const string ModelName = "TimeWarpArchitecture";
  internal const string SolutionFile = "timewarp-architecture.slnx";

  internal const string ConventionAnalyzersBasis =
    "Root Directory.Build.props attaches the convention analyzers to every project.";
  internal const string PlatformBasis =
    "AGENTS.md (Platform NuGet vs project reference) and the slnx: foundation, libraries, and analyzers are platform packages that apps consume.";
  internal const string IdsBasis =
    "skills/tw-feature-placement: web-domain and web-contracts reference web-ids, which references only the [TypedId] generator.";
  internal const string ContractsShareBasis =
    "skills/tw-slice-isolation: shared API shapes live in a contracts assembly, and a reference to it is free.";
  internal const string RouteScanBasis =
    "aspire-app-host.csproj and yarp.csproj (task 107): contracts are compile-time references so the ingress generator and TWA0017 see the routes.";
  internal const string MailVerificationBasis =
    "Task 736-003: PrincipalEmailVerification sends confirmation codes through the outbound IEmailSender port.";
  internal const string MailAdapterBasis =
    "Task 726 Decision 1: optional transports reference Mail. The template host references neither adapter.";
  internal const string AiBasis =
    "web-server.csproj: the server-side chat client (Microsoft.Extensions.AI.OpenAI) stays in web-server.";
  internal const string LayerQuestion =
    "Task 589 Notes Q1: no doc states the direction between these layers; the edge is allowed as the code has it.";
  internal const string HostQuestion =
    "Task 589 Notes Q2: host wiring (Aspire service defaults, web-server hosting web-spa) is not documented; allowed as the code has it.";
  internal const string TestsQuestion =
    "Task 589 Notes Q3: no doc states what a test project may reference; allowed as the code has it.";

  internal const string ContractsNotDomainSource =
    "skills/tw-aggregate-pattern: contracts must not reference domain.";
  internal const string IdsOnlySource =
    "skills/tw-feature-placement: web-ids references only the [TypedId] generator.";
  internal const string AppHostSource =
    "aspire-app-host.csproj: no ProjectReference to api-server, grpc-server, web-server, or yarp.";
  internal const string AiSource =
    "web-server.csproj: the chat API key stays in web-server; the WASM client never references it.";

  internal static readonly IReadOnlyDictionary<string, string> AssemblyNameOverrides =
    new Dictionary<string, string>(StringComparer.Ordinal)
    {
      ["web-spa"] = "Web.Spa",
      ["timewarp-mail-inbound"] = "TimeWarp.Mail.Inbound",
      ["timewarp-mail-inbound-resend"] = "TimeWarp.Mail.Inbound.Resend",
    };

  internal static readonly IReadOnlyList<PackageDeclaration> Packages =
  [
    new("Foundation", null, null),
    new("FoundationContracts", "Foundation", "foundation-contracts"),
    new("FoundationContractsGenerators", "Foundation", "foundation-contracts-generators"),
    new("FoundationDomain", "Foundation", "foundation-domain"),
    new("FoundationApplication", "Foundation", "foundation-application"),
    new("FoundationInfrastructure", "Foundation", "foundation-infrastructure"),
    new("FoundationServer", "Foundation", "foundation-server"),

    new("Libraries", null, null),
    new("Modules", "Libraries", "timewarp-modules"),
    new("Identity", "Libraries", "timewarp-identity"),
    new("Mail", "Libraries", "timewarp-mail"),
    new("MailInbound", "Libraries", AssemblyNameOf("timewarp-mail-inbound")),
    new("MailInboundResend", "Libraries", AssemblyNameOf("timewarp-mail-inbound-resend")),
    new("MailResend", "Libraries", "timewarp-mail-resend"),
    new("MailSmtp", "Libraries", "timewarp-mail-smtp"),
    new("X402", "Libraries", "timewarp-402"),

    new("Analyzers", null, null),
    new("Attributes", "Analyzers", "timewarp-architecture-attributes"),
    new("Generators", "Analyzers", "timewarp-architecture-analyzers"),
    new("ConventionAnalyzers", "Analyzers", "timewarp-architecture-convention-analyzers"),

    new("ContainerApps", null, null),
    new("Api", "ContainerApps", null),
    new("ApiContracts", "Api", "api-contracts"),
    new("ApiDomain", "Api", "api-domain"),
    new("ApiApplication", "Api", "api-application"),
    new("ApiInfrastructure", "Api", "api-infrastructure"),
    new("ApiServer", "Api", "api-server"),
    new("Grpc", "ContainerApps", null),
    new("GrpcContracts", "Grpc", "grpc-contracts"),
    new("GrpcDomain", "Grpc", "grpc-domain"),
    new("GrpcApplication", "Grpc", "grpc-application"),
    new("GrpcInfrastructure", "Grpc", "grpc-infrastructure"),
    new("GrpcServer", "Grpc", "grpc-server"),
    new("Web", "ContainerApps", null),
    new("WebIds", "Web", "web-ids"),
    new("WebContracts", "Web", "web-contracts"),
    new("WebDomain", "Web", "web-domain"),
    new("WebApplication", "Web", "web-application"),
    new("WebInfrastructure", "Web", "web-infrastructure"),
    new("WebServer", "Web", "web-server"),
    new("WebSpa", "Web", "Web.Spa"),
    new("WebDevToolsHost", "Web", "dev-tools-host"),
    new("Aspire", "ContainerApps", null),
    new("AspireServiceDefaults", "Aspire", "aspire-service-defaults"),
    new("AspireAppHost", "Aspire", "aspire-app-host"),
    new("Yarp", "ContainerApps", "yarp"),

    new("Tests", null, null),
    new("Testing", "Tests", "timewarp-testing"),
    new("FoundationDomainTests", "Tests", "foundation-domain-tests"),
    new("FoundationApplicationTests", "Tests", "foundation-application-tests"),
    new("FoundationContractsTests", "Tests", "foundation-contracts-tests"),
    new("FoundationInfrastructureTests", "Tests", "foundation-infrastructure-tests"),
    new("IdentityTests", "Tests", "timewarp-identity-tests"),
    new("MailAdapterTests", "Tests", "mail-adapter-tests"),
    new("MailInboundTests", "Tests", "mail-inbound-tests"),
    new("X402Tests", "Tests", "timewarp-402-tests"),
    new("AnalyzersTests", "Tests", "timewarp-architecture-analyzers-tests"),
    new("SourceGeneratorTests", "Tests", "timewarp-architecture-sourcegenerator-tests"),
    new("ApiServerIntegrationTests", "Tests", "api-server-integration-tests"),
    new("WebDomainTests", "Tests", "web-domain-tests"),
    new("WebContractsTests", "Tests", "web-contracts-tests"),
    new("OwnershipTeaching", "Tests", "ownership-teaching"),
    new("WebInfrastructureTests", "Tests", "web-infrastructure-tests"),
    new("WebServerIntegrationTests", "Tests", "web-server-integration-tests"),
    new("WebSpaIntegrationTests", "Tests", "web-spa-integration-tests"),
    new("WebSpaPlaywrightTests", "Tests", "web-spa-playwright-tests"),
    new("AspireTests", "Tests", "aspire-tests"),
    new("YarpIntegrationTests", "Tests", "yarp-integration-tests"),
    new("AgentIdentityCliTests", "Tests", "agent-identity-cli-tests"),
    new("ArchitectureStartTests", "Tests", "architecture-start-tests"),
    new("DevCliTests", "Tests", "dev-cli-tests"),
    new("ArchitectureConformanceTests", "Tests", "architecture-conformance-tests"),

    new("ThirdParty", null, null),
    new("OpenAiClient", "ThirdParty", "Microsoft.Extensions.AI.OpenAI"),
  ];

  internal static readonly IReadOnlyList<AllowedEdge> AllowedEdges =
  [
    new("FoundationContracts", "FoundationContractsGenerators", LayerQuestion),
    new("FoundationApplication", "FoundationContracts", LayerQuestion),
    new("FoundationApplication", "FoundationDomain", LayerQuestion),
    new("FoundationApplication", "Modules", LayerQuestion),
    new("FoundationInfrastructure", "FoundationApplication", LayerQuestion),
    new("FoundationServer", "FoundationInfrastructure", LayerQuestion),
    new("Identity", "FoundationDomain", LayerQuestion),
    new("Identity", "Generators", LayerQuestion),
    new("Identity", "Attributes", LayerQuestion),
    new("Mail", "Modules", LayerQuestion),
    new("MailInbound", "Mail", "RFC 736 Decision 2: the inbox issues the outbound Reply-To."),
    new("MailInbound", "Modules", LayerQuestion),
    new("MailInboundResend", "MailInbound", "Task 736 Decision 6 places the receiver in an optional inbox adapter."),
    new("MailInbound", "Identity", LayerQuestion),
    new("MailInbound", "Mail", MailVerificationBasis),
    new("MailResend", "Mail", MailAdapterBasis),
    new("MailSmtp", "Mail", MailAdapterBasis),
    new("X402", "Identity", LayerQuestion),
    new("Generators", "Attributes", LayerQuestion),

    new("ApiContracts", "FoundationContracts", PlatformBasis),
    new("ApiContracts", "FoundationContractsGenerators", PlatformBasis),
    new("ApiContracts", "Attributes", PlatformBasis),
    new("ApiContracts", "Identity", PlatformBasis),
    new("ApiApplication", "FoundationApplication", PlatformBasis),
    new("ApiApplication", "Modules", PlatformBasis),
    new("ApiApplication", "Identity", PlatformBasis),
    new("ApiApplication", "ApiContracts", LayerQuestion),
    new("ApiApplication", "ApiDomain", LayerQuestion),
    new("ApiInfrastructure", "FoundationInfrastructure", PlatformBasis),
    new("ApiInfrastructure", "Identity", PlatformBasis),
    new("ApiInfrastructure", "ApiApplication", LayerQuestion),
    new("ApiServer", "FoundationServer", PlatformBasis),
    new("ApiServer", "Generators", PlatformBasis),
    new("ApiServer", "Attributes", PlatformBasis),
    new("ApiServer", "AspireServiceDefaults", HostQuestion),
    new("ApiServer", "ApiInfrastructure", LayerQuestion),
    new("ApiServer", "ApiContracts", LayerQuestion),

    new("GrpcDomain", "FoundationDomain", PlatformBasis),
    new("GrpcContracts", "FoundationContracts", PlatformBasis),
    new("GrpcApplication", "FoundationApplication", PlatformBasis),
    new("GrpcApplication", "GrpcContracts", LayerQuestion),
    new("GrpcApplication", "GrpcDomain", LayerQuestion),
    new("GrpcInfrastructure", "FoundationInfrastructure", PlatformBasis),
    new("GrpcInfrastructure", "GrpcApplication", LayerQuestion),
    new("GrpcServer", "FoundationServer", PlatformBasis),
    new("GrpcServer", "AspireServiceDefaults", HostQuestion),
    new("GrpcServer", "GrpcInfrastructure", LayerQuestion),

    new("WebIds", "Generators", IdsBasis),
    new("WebDomain", "FoundationDomain", PlatformBasis),
    new("WebDomain", "Attributes", PlatformBasis),
    new("WebDomain", "Generators", PlatformBasis),
    new("WebDomain", "Identity", PlatformBasis),
    new("WebDomain", "WebIds", IdsBasis),
    new("WebContracts", "FoundationContracts", PlatformBasis),
    new("WebContracts", "FoundationContractsGenerators", PlatformBasis),
    new("WebContracts", "Attributes", PlatformBasis),
    new("WebContracts", "Identity", PlatformBasis),
    new("WebContracts", "WebIds", IdsBasis),
    new("WebApplication", "FoundationApplication", PlatformBasis),
    new("WebApplication", "Identity", PlatformBasis),
    new("WebApplication", "Mail", PlatformBasis),
    new("WebApplication", "X402", PlatformBasis),
    new("WebApplication", "WebContracts", LayerQuestion),
    new("WebApplication", "WebDomain", LayerQuestion),
    new("WebInfrastructure", "FoundationInfrastructure", PlatformBasis),
    new("WebInfrastructure", "Identity", PlatformBasis),
    new("WebInfrastructure", "Generators", PlatformBasis),
    new("WebInfrastructure", "WebApplication", LayerQuestion),
    new("WebServer", "FoundationServer", PlatformBasis),
    new("WebServer", "Mail", PlatformBasis),
    new("WebServer", "MailInbound", "Task 752: Development Mail Explorer runs an isolated in-memory inbox without the optional Resend adapter."),
    new("WebServer", "Generators", PlatformBasis),
    new("WebServer", "Attributes", PlatformBasis),
    new("WebServer", "AspireServiceDefaults", HostQuestion),
    new("WebServer", "WebInfrastructure", LayerQuestion),
    new("WebServer", "WebContracts", LayerQuestion),
    new("WebServer", "WebSpa", HostQuestion),
    new("WebServer", "OpenAiClient", AiBasis),
    new("WebSpa", "Generators", PlatformBasis),
    new("WebSpa", "WebContracts", ContractsShareBasis),
    new("WebSpa", "ApiContracts", ContractsShareBasis),
    new("WebSpa", "GrpcContracts", ContractsShareBasis),

    new("AspireServiceDefaults", "FoundationContracts", PlatformBasis),
    new("AspireServiceDefaults", "Identity", PlatformBasis),
    new("AspireAppHost", "FoundationContracts", PlatformBasis),
    new("AspireAppHost", "Generators", PlatformBasis),
    new("AspireAppHost", "WebContracts", RouteScanBasis),
    new("AspireAppHost", "ApiContracts", RouteScanBasis),
    new("Yarp", "FoundationServer", PlatformBasis),
    new("Yarp", "Generators", PlatformBasis),
    new("Yarp", "AspireServiceDefaults", HostQuestion),
    new("Yarp", "WebContracts", RouteScanBasis),
    new("Yarp", "ApiContracts", RouteScanBasis),

    new("Testing", "ApiServer", TestsQuestion),
    new("Testing", "WebServer", TestsQuestion),
    new("Testing", "Yarp", TestsQuestion),
    new("Testing", "Identity", TestsQuestion),
    new("FoundationDomainTests", "FoundationDomain", TestsQuestion),
    new("FoundationDomainTests", "Generators", TestsQuestion),
    new("FoundationApplicationTests", "FoundationApplication", TestsQuestion),
    new("FoundationContractsTests", "FoundationContracts", TestsQuestion),
    new("FoundationInfrastructureTests", "FoundationInfrastructure", TestsQuestion),
    new("FoundationInfrastructureTests", "Generators", TestsQuestion),
    new("FoundationInfrastructureTests", "Attributes", TestsQuestion),
    new("IdentityTests", "Identity", TestsQuestion),
    new("IdentityTests", "Testing", TestsQuestion),
    new("MailAdapterTests", "MailResend", TestsQuestion),
    new("MailAdapterTests", "MailSmtp", TestsQuestion),
    new("MailInboundTests", "MailInbound", TestsQuestion),
    new("MailInboundTests", "MailInboundResend", TestsQuestion),
    new("X402Tests", "X402", TestsQuestion),
    new("AnalyzersTests", "Generators", TestsQuestion),
    new("SourceGeneratorTests", "FoundationContractsGenerators", TestsQuestion),
    new("SourceGeneratorTests", "Generators", TestsQuestion),
    new("SourceGeneratorTests", "Attributes", TestsQuestion),
    new("ApiServerIntegrationTests", "AspireAppHost", TestsQuestion),
    new("WebDomainTests", "WebDomain", TestsQuestion),
    new("WebContractsTests", "WebContracts", TestsQuestion),
    new("OwnershipTeaching", "FoundationDomain", TestsQuestion),
    new("OwnershipTeaching", "Generators", TestsQuestion),
    new("WebInfrastructureTests", "MailInbound", TestsQuestion),
    new("WebInfrastructureTests", "MailInboundResend", TestsQuestion),
    new("WebInfrastructureTests", "OwnershipTeaching", TestsQuestion),
    new("WebInfrastructureTests", "WebInfrastructure", TestsQuestion),
    new("WebInfrastructureTests", "Testing", TestsQuestion),
    new("WebServerIntegrationTests", "FoundationServer", TestsQuestion),
    new("WebServerIntegrationTests", "Testing", TestsQuestion),
    new("WebServerIntegrationTests", "WebContracts", TestsQuestion),
    new("WebServerIntegrationTests", "WebServer", TestsQuestion),
    new("WebSpaIntegrationTests", "AspireAppHost", TestsQuestion),
    new("WebSpaIntegrationTests", "Testing", TestsQuestion),
    new("WebSpaIntegrationTests", "WebServer", TestsQuestion),
    new("WebSpaIntegrationTests", "WebSpa", TestsQuestion),
    new("WebSpaPlaywrightTests", "Testing", TestsQuestion),
    new("WebSpaPlaywrightTests", "WebContracts", TestsQuestion),
    new("WebSpaPlaywrightTests", "WebServer", TestsQuestion),
    new("WebSpaPlaywrightTests", "WebSpa", TestsQuestion),
    new("AspireTests", "AspireAppHost", TestsQuestion),
    new("AspireTests", "AspireServiceDefaults", TestsQuestion),
    new("YarpIntegrationTests", "Testing", TestsQuestion),
    new("AgentIdentityCliTests", "Identity", TestsQuestion),
  ];

  internal static readonly IReadOnlyList<DocumentedRefusal> Refusals =
  [
    new("FoundationContracts", "FoundationDomain", ContractsNotDomainSource),
    new("ApiContracts", "ApiDomain", ContractsNotDomainSource),
    new("GrpcContracts", "GrpcDomain", ContractsNotDomainSource),
    new("WebContracts", "WebDomain", ContractsNotDomainSource),
    new("WebIds", "WebDomain", IdsOnlySource),
    new("WebIds", "WebContracts", IdsOnlySource),
    new("WebIds", "FoundationDomain", IdsOnlySource),
    new("WebIds", "Identity", IdsOnlySource),
    new("AspireAppHost", "ApiServer", AppHostSource),
    new("AspireAppHost", "GrpcServer", AppHostSource),
    new("AspireAppHost", "WebServer", AppHostSource),
    new("AspireAppHost", "Yarp", AppHostSource),
    new("WebServer", "MailResend", MailAdapterBasis),
    new("WebServer", "MailSmtp", MailAdapterBasis),
    new("WebApplication", "MailResend", MailAdapterBasis),
    new("WebApplication", "MailSmtp", MailAdapterBasis),
    new("WebSpa", "MailResend", MailAdapterBasis),
    new("WebSpa", "MailSmtp", MailAdapterBasis),
    new("WebSpa", "OpenAiClient", AiSource),
    new("WebApplication", "OpenAiClient", AiSource),
    new("WebInfrastructure", "OpenAiClient", AiSource),
    new("WebContracts", "OpenAiClient", AiSource),
  ];

  internal static PackageModelDefinition Definition()
  {
    PackageModelBuilder packageModelBuilder = PackageModel.Named(ModelName);
    foreach (PackageDeclaration packageDeclaration in Packages)
    {
      PackageBuilder packageBuilder = packageModelBuilder.Package(packageDeclaration.Name);
      if (packageDeclaration.Parent is not null) packageBuilder.In(packageDeclaration.Parent);
      if (packageDeclaration.BoundName is not null) packageBuilder.BoundTo(packageDeclaration.BoundName);
      packageBuilder.Done();
    }

    foreach (PackageDeclaration packageDeclaration in Packages)
    {
      if (packageDeclaration.BoundName is null || packageDeclaration.Name == "ConventionAnalyzers") continue;
      if (packageDeclaration.Parent == "ThirdParty") continue;
      packageModelBuilder.Depends(packageDeclaration.Name, "ConventionAnalyzers");
    }

    foreach (AllowedEdge allowedEdge in AllowedEdges)
    {
      packageModelBuilder.Depends(allowedEdge.Client, allowedEdge.Supplier);
    }

    return packageModelBuilder.Build();
  }

  internal static string AssemblyNameOf(string projectName) =>
    AssemblyNameOverrides.TryGetValue(projectName, out string? assemblyName) ? assemblyName : projectName;

  internal static string BoundNameOf(string packageName)
  {
    foreach (PackageDeclaration packageDeclaration in Packages)
    {
      if (packageDeclaration.Name == packageName && packageDeclaration.BoundName is not null)
      {
        return packageDeclaration.BoundName;
      }
    }

    throw new InvalidOperationException($"Package '{packageName}' is not declared with a bound name.");
  }
}

internal sealed record PackageDeclaration(string Name, string? Parent, string? BoundName);

internal sealed record AllowedEdge(string Client, string Supplier, string Basis);

internal sealed record DocumentedRefusal(string Client, string Supplier, string Source);
