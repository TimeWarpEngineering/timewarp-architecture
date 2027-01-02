#region Purpose
// Constants, platform package list and the variant matrix for dev template-smoke.
#endregion
#region Design
// Regression gate for task 115: template sourceName is TimeWarp.Architecture, so package-id literals
// TimeWarp.Architecture.* used to rewrite to SmokeDefault.* and break restore. Smoke always generates
// with names different from sourceName (SmokeDefault, SmokeNoPostgres, ...) so rewrite bugs surface.
// Matrix: defaults, each flag off on its own (task 373 added web, grpc and yarp - a flag nobody
// generates off is a flag whose off output nobody builds), plus two multi-flag shapes. SmokeWebOnly
// (task 528) is the web-only app (api, grpc and yarp off; postgres on) the first instance repo uses.
// SmokeNoApiNoGrpc keeps yarp and web and turns api and grpc off, the ingress app that drops both
// backend servers. Not the power set - only combinations an org repo is generated with.
// Packs the template AND monorepo platform packages (foundation + analyzers/generators/attributes +
// modules + identity) into a local feed. TimeWarp.Contracts restores from nuget.org at the
// Directory.Packages.props pin. Published nuget.org pins lag monorepo API surface; smoke validates
// "this branch's template + this branch's packages".
// Task 722: the nightly matrix includes both PR builds and all remaining flag combinations.
// PlatformPackageProjects packs identity and TimeWarp.402 because generated apps
// take them as packages. Without that pack, the published identity floor collides
// with the smoke pins. ExcludedFamilies is what a flag-off tier asserts absent.
// DottedSmokeName is generate-only. It asserts that appNameKebab turns the dotted name into
// DottedSmokeKebabName, and that the solution file is that kebab name plus .slnx.
#endregion

namespace DevCli.Services;

internal static class TemplateSmokeMatrix
{
  public const string TemplateProject =
    "timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj";

  public const string TemplatePackageId = "TimeWarp.Architecture";
  public const string TemplateShortName = "timewarp-architecture";

  public const string SmokePackageVersion = "2.0.0-smoke";

  public static readonly string[] PlatformPackageProjects =
  [
    "source/analyzers/timewarp-architecture-attributes/timewarp-architecture-attributes.csproj",
    "source/analyzers/timewarp-architecture-convention-analyzers/timewarp-architecture-convention-analyzers.csproj",
    "source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj",
    "source/foundation/foundation-domain/foundation-domain.csproj",
    "source/foundation/foundation-contracts/foundation-contracts.csproj",
    "source/foundation/foundation-application/foundation-application.csproj",
    "source/foundation/foundation-infrastructure/foundation-infrastructure.csproj",
    "source/foundation/foundation-server/foundation-server.csproj",
    "source/libraries/timewarp-modules/timewarp-modules.csproj",
    "source/libraries/timewarp-identity/timewarp-identity.csproj",
    "source/libraries/timewarp-mail/timewarp-mail.csproj",
    "source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj",
    "source/libraries/timewarp-402/timewarp-402.csproj",
  ];

  public static readonly (string Name, string[] ExtraArgs, string[] ExcludedFamilies)[] PullRequestVariants =
  [
    ("SmokeDefault", [], []),
    ("SmokeNoPostgres", ["--postgres", "false"], []),
  ];

  public static readonly (string Name, string[] ExtraArgs, string[] ExcludedFamilies)[] SmokeMatrix =
  [
    .. PullRequestVariants,
    ("SmokeTenancy", ["--tenancy", "true"], []),
    ("SmokeNoApi", ["--api", "false"], ["api"]),
    ("SmokeNoWeb", ["--web", "false"], ["web"]),
    ("SmokeNoGrpc", ["--grpc", "false"], ["grpc"]),
    ("SmokeNoYarp", ["--yarp", "false"], ["yarp"]),
    ("SmokeNoApiNoGrpc", ["--api", "false", "--grpc", "false"], ["api", "grpc"]),
    ("SmokeWebOnly", ["--api", "false", "--grpc", "false", "--yarp", "false"], ["api", "grpc", "yarp"]),
  ];

  public const string DottedSmokeName = "Contoso.Shop";
  public const string DottedSmokeKebabName = "contoso-shop";

  public static readonly string[] RemovedTemplateSymbols =
  [
    "foundationPackages",
    "analyzerPackages",
    "identityPackages",
  ];
}
