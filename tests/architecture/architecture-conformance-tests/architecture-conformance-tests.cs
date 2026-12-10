#region Purpose
// Proves the package model is well formed, refuses each documented rule, and that the solution conforms.
#endregion

#region Design
// The solution check reads timewarp-architecture.slnx with TimeWarp.Muundo.Conformance. Its namespace
// reader opens every project in an MSBuildWorkspace and compiles it, so the source generators that
// the analyzer projects build must already be on disk. MSBuildWorkspace evaluates Debug unless told
// otherwise, and SolutionConformance.Check takes no MSBuild properties, so this test puts its own
// build configuration in the Configuration environment variable first. The workspace build host
// inherits it, and MSBuild reads it as a property. `dev test` builds Release before it runs tests.
//
// The check passes on warnings. Unclaimed names are namespaces and NuGet ids the model does not bind.
// A project the model leaves out would also be only a warning, so the test checks that every project
// the solution lists is bound by a package.
//
// Unlisted projects are *.csproj files under the solution's directory that the slnx does not name.
// The test prints each one and leaves them warnings. The known ones belong elsewhere on purpose:
// timewarp-templates has its own solution, the api and web Jaribu aggregators and
// timewarp-testing-tests are discovered by dev test globs, and evals/contracts/fixtures is an eval
// fixture. Muundo 1.0.0-beta.6 has no option to exclude a directory (its only skip rules are
// .gitignore, dot directories, bin, and obj), so UnlistedProjectsAreErrors stays off (task 590).
#endregion

namespace ArchitectureConformance_;

internal class Model_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Model_Given_>();

  public static Task Definition_Should_PassDefinitionValidator()
  {
    PackageModelDefinition packageModelDefinition = ArchitecturePackageModel.Definition();
    DefinitionValidator.Validate(packageModelDefinition).ShouldBeEmpty();
    packageModelDefinition.Diagnostics.ShouldBeEmpty();
    packageModelDefinition.Name.ShouldBe(ArchitecturePackageModel.ModelName);
    return Task.CompletedTask;
  }

  public static Task Definition_Should_RefuseEachDocumentedRule()
  {
    PackageModelDefinition packageModelDefinition = ArchitecturePackageModel.Definition();
    foreach (DocumentedRefusal documentedRefusal in ArchitecturePackageModel.Refusals)
    {
      ArchitecturePackageModel.AllowedEdges
        .Where(allowedEdge => allowedEdge.Client == documentedRefusal.Client && allowedEdge.Supplier == documentedRefusal.Supplier)
        .ShouldBeEmpty($"{documentedRefusal.Client} -> {documentedRefusal.Supplier} is refused by {documentedRefusal.Source}");

      ObservedDependency observedDependency = new
      (
        ArchitecturePackageModel.BoundNameOf(documentedRefusal.Client),
        ArchitecturePackageModel.BoundNameOf(documentedRefusal.Supplier)
      );
      PackageConformanceResult packageConformanceResult = PackageConformance.Check(packageModelDefinition, [observedDependency]);
      packageConformanceResult.UnclaimedNames.ShouldBeEmpty();
      packageConformanceResult.Violations.ShouldHaveSingleItem($"{documentedRefusal.Client} -> {documentedRefusal.Supplier}: {documentedRefusal.Source}");
    }

    return Task.CompletedTask;
  }

  public static Task AllowedEdges_Should_EachNameABasis()
  {
    foreach (AllowedEdge allowedEdge in ArchitecturePackageModel.AllowedEdges)
    {
      allowedEdge.Basis.ShouldNotBeNullOrWhiteSpace($"{allowedEdge.Client} -> {allowedEdge.Supplier}");
    }

    return Task.CompletedTask;
  }
}

internal class Solution_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Solution_Given_>();

  public static Task Check_Should_FindNoRefusedEdge()
  {
    string solutionPath = SolutionPath();
    PackageModelDefinition packageModelDefinition = ArchitecturePackageModel.Definition();

    string? configuration = typeof(Solution_Given_).Assembly
      .GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration;
    if (!string.IsNullOrEmpty(configuration))
    {
      Environment.SetEnvironmentVariable("Configuration", configuration);
    }

    System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
    ConformanceCheckResult conformanceCheckResult = SolutionConformance.Check(packageModelDefinition, solutionPath);
    Console.WriteLine
    (
      $"Conformance check: {stopwatch.Elapsed.TotalSeconds:0.0}s, {conformanceCheckResult.Violations.Count} refused, " +
      $"{conformanceCheckResult.UnclaimedNames.Count} unclaimed names (warnings), " +
      $"{conformanceCheckResult.UnlistedProjects.Count} unlisted projects (warnings)."
    );
    foreach (UnlistedProjectFinding unlistedProjectFinding in conformanceCheckResult.UnlistedProjects)
    {
      Console.WriteLine($"warning: {unlistedProjectFinding.Message}");
    }

    conformanceCheckResult.ThrowIfFailed();

    HashSet<string> unclaimedNames = conformanceCheckResult.UnclaimedNames
      .Select(unclaimedNameFinding => unclaimedNameFinding.Name)
      .ToHashSet(StringComparer.Ordinal);
    SolutionReadResult solutionReadResult = SolutionReader.Read(solutionPath);
    foreach (ObservedNode observedNode in solutionReadResult.Graph.Nodes)
    {
      if (observedNode.Kind != ObservedNodeKind.Project) continue;
      string assemblyName = ArchitecturePackageModel.AssemblyNameOf(observedNode.Name);
      packageModelDefinition.FindPackageByBoundName(assemblyName)
        .ShouldNotBeNull($"Project '{observedNode.Name}' (assembly '{assemblyName}') has no package in the model.");
      unclaimedNames.ShouldNotContain(observedNode.Name, $"Muundo names project '{observedNode.Name}' by a name the model does not bind.");
      unclaimedNames.ShouldNotContain(assemblyName, $"Muundo names project '{observedNode.Name}' by a name the model does not bind.");
    }

    return Task.CompletedTask;
  }

  private static string SolutionPath()
  {
    string? root = AppContext.BaseDirectory;
    while (root is not null && !File.Exists(Path.Combine(root, ArchitecturePackageModel.SolutionFile)))
    {
      root = Path.GetDirectoryName(root);
    }

    root.ShouldNotBeNull();
    return Path.Combine(root, ArchitecturePackageModel.SolutionFile);
  }
}
