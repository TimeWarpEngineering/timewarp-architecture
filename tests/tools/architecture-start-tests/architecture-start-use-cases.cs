#region Purpose
// URL-to-app use case model: the flow a shell agent runs from the architecture start page.
#endregion

#region Design
// One subject, AppFactory. Human and ShellAgent both start CreateApp. CreateApp always includes
// template install, generation, the git commit the dev CLI requires, and dev CLI install.
// Conditional extends sit on CreateApp's extension points: a missing .NET SDK, non-default flags,
// harness skill wiring, rebrand, demo removal, the first feature slice, and proof gates.
// SkillMap is the link from each use case to the skill directory under skills/ and to the sandbox
// scenario id. PeleDiagram is UseCaseDiagram.Emit of this model, so the checked-in diagram cannot
// name a use case the model does not.
// SdkVersion is the global.json pin. SdkFeatureBand is that pin's major.minor prefix with the
// trailing dot, so latestFeature roll-forward cannot name a different band. The install command
// is what the bootstrap skill runs when none is present. InstallSdk's sandbox id is sdk-probe:
// the runfile confirms a live SDK in that band. The missing-SDK decision is SdkIsInstalled.
#endregion

namespace TimeWarp.Architecture.Bootstrap;

/// <summary>
/// The URL-to-app use case model and the skills and sandbox scenarios it points at.
/// </summary>
internal static class ArchitectureStartUseCases
{
  public const string ModelName = "ArchitectureStart";
  public const string SubjectName = "AppFactory";
  public const string Human = "Human";
  public const string ShellAgent = "ShellAgent";
  public const string CreateApp = "CreateApp";
  public const string SdkVersion = "11.0.100";

  /// <summary>
  /// Major.minor prefix of <see cref="SdkVersion"/>, including the trailing dot.
  /// <c>latestFeature</c> roll-forward treats any SDK in this band as satisfying the pin.
  /// </summary>
  public static string SdkFeatureBand => FeatureBand(SdkVersion);

  public const string DiagramRelativePath = "skills/tw-architecture-start/use-case-diagram.mmd";

  public const string BootstrapSkill = "tw-architecture-start";
  public const string BrandSkill = "tw-brand";
  public const string SliceSkill = "tw-slice-isolation";
  public const string PlacementSkill = "tw-feature-placement";
  public const string ContractsSkill = "tw-web-api-contracts";
  public const string AggregateSkill = "tw-aggregate-pattern";
  public const string BlazorSkill = "tw-blazor";

  /// <summary>The command the bootstrap skill runs when <see cref="SdkIsInstalled"/> is false.</summary>
  public static string SdkInstallCommand => $"dotnetup sdk install {SdkVersion}";

  /// <summary>The built model. Build has already run <see cref="DefinitionValidator"/>.</summary>
  public static UseCaseModelDefinition Definition() =>
    UseCaseModel.Named(ModelName)
      .Actor(Human)
      .Actor(ShellAgent, "Shell agent")
      .Subject(SubjectName, "URL-to-app", classifier: "ArchitectureStartSkill")
      .UseCase(CreateApp, "Create app from the start URL")
        .In(SubjectName)
        .ExtensionPoint("sdkMissing", "SDK missing")
        .ExtensionPoint("chooseFlags", "template flags")
        .ExtensionPoint("wireSkills", "skills wiring")
        .ExtensionPoint("rebrand", "rebrand")
        .ExtensionPoint("removeDemos", "demo removal")
        .ExtensionPoint("firstSlice", "first feature slice")
        .ExtensionPoint("verify", "verification")
        .Done()
      .UseCase("InstallTemplate", "Install the template").In(SubjectName).Done()
      .UseCase("GenerateApp", "Generate the app").In(SubjectName).Done()
      .UseCase("InitGit", "Initialize git").In(SubjectName).Done()
      .UseCase("InstallDevCli", "Install the dev CLI").In(SubjectName).Done()
      .UseCase("InstallSdk", "Install the .NET SDK").In(SubjectName).Done()
      .UseCase("ChooseFlags", "Choose template flags").In(SubjectName).Done()
      .UseCase("WireSkills", "Wire skills into the harness").In(SubjectName).Done()
      .UseCase("RebrandApp", "Rebrand the app").In(SubjectName).Done()
      .UseCase("RemoveDemoSlices", "Remove demo slices").In(SubjectName).Done()
      .UseCase("AddFirstSlice", "Scaffold the first feature slice").In(SubjectName).Done()
      .UseCase("VerifyApp", "Run proof gates").In(SubjectName).Done()
      .Associate(Human, CreateApp)
      .Associate(ShellAgent, CreateApp)
      .Include(CreateApp, "InstallTemplate")
      .Include(CreateApp, "GenerateApp")
      .Include(CreateApp, "InitGit")
      .Include(CreateApp, "InstallDevCli")
      .Extend("InstallSdk", CreateApp, "sdkMissing", ".NET SDK from global.json is missing")
      .Extend("ChooseFlags", CreateApp, "chooseFlags", "the request names feature flags")
      .Extend("WireSkills", CreateApp, "wireSkills", "the harness has no TimeWarp skills yet")
      .Extend("RebrandApp", CreateApp, "rebrand", "the product name or colors differ from the template")
      .Extend("RemoveDemoSlices", CreateApp, "removeDemos", "demo slices are not the product")
      .Extend("AddFirstSlice", CreateApp, "firstSlice", "the description names a first feature")
      .Extend("VerifyApp", CreateApp, "verify", "the app should be proven")
      .Build();

  /// <summary>Pele <c>usecase-beta</c> text for <see cref="Definition"/>.</summary>
  public static string PeleDiagram => UseCaseDiagram.Emit(Definition());

  /// <summary>
  /// True when <paramref name="listedSdkLines"/> contains an SDK in <see cref="SdkFeatureBand"/>.
  /// Each line is one row of <c>dotnet --list-sdks</c>.
  /// </summary>
  public static bool SdkIsInstalled(IEnumerable<string> listedSdkLines)
  {
    ArgumentNullException.ThrowIfNull(listedSdkLines);
    foreach (string line in listedSdkLines)
    {
      string trimmed = line.Trim();
      if (trimmed.Length == 0)
      {
        continue;
      }

      string version = trimmed.Split(' ')[0];
      if (version.StartsWith(SdkFeatureBand, StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }

  private static string FeatureBand(string sdkVersion)
  {
    ArgumentException.ThrowIfNullOrEmpty(sdkVersion);
    int firstDot = sdkVersion.IndexOf('.', StringComparison.Ordinal);
    int secondDot = firstDot < 0
      ? -1
      : sdkVersion.IndexOf('.', firstDot + 1, StringComparison.Ordinal);
    if (secondDot < 0)
    {
      throw new ArgumentException(
        $"SDK version '{sdkVersion}' has no major.minor feature band.",
        nameof(sdkVersion));
    }

    return sdkVersion[..(secondDot + 1)];
  }

  /// <summary>Every use case, the skill directories it points at, and the sandbox scenario id.</summary>
  public static IReadOnlyList<SkillMap> Maps { get; } =
  [
    new(CreateApp, "generated-app", [BootstrapSkill]),
    new("InstallTemplate", "template-installed-in-empty-home", [BootstrapSkill]),
    new("GenerateApp", "dotnet-new", [BootstrapSkill]),
    new("InitGit", "git-commit", [BootstrapSkill]),
    new("InstallDevCli", "dev-self-install", [BootstrapSkill]),
    new("InstallSdk", "sdk-probe", [BootstrapSkill]),
    new("ChooseFlags", "feature-flags", [BootstrapSkill]),
    new("WireSkills", "local-skills", [BootstrapSkill]),
    new("RebrandApp", "brand-product-name", [BrandSkill]),
    new("RemoveDemoSlices", "demo-slice-targets", [SliceSkill]),
    new("AddFirstSlice", "first-slice-skills", [PlacementSkill, ContractsSkill, AggregateSkill, BlazorSkill]),
    new("VerifyApp", "proof-gates", [BootstrapSkill]),
  ];

  /// <summary>One use case's skills and sandbox scenario.</summary>
  internal sealed record SkillMap(string UseCase, string Scenario, IReadOnlyList<string> Skills);
}
