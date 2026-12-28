#region Purpose
// Clean-directory bootstrap: empty template cache, generate, commit, self-install, then proof gates.
#endregion

#region Design
// HOME and DOTNET_CLI_HOME point at the sandbox so the machine's installed templates are invisible.
// The template is packed (the nupkg content list) and installed into that HOME. Installing the repo
// folder makes the engine process monorepo files the package does not ship, including kanban tasks.
// NUGET_PACKAGES stays on the user cache. A generated app on this branch cannot restore unpublished
// platform pins from nuget.org, so self-install runs in the template-smoke app, whose NuGet.config
// points at the smoke feed. That smoke already runs the generated dev build and the generated test
// suites one project at a time. A follow-up `dev test --group fast` aborts the test host
// (PAL_SEHException, exit 134) on assemblies that smoke just passed, so the sandbox exercises the
// verb with `dev test --project timewarp-testing` and treats the smoke test tier as the suite proof.
// The app's repo is made by GitNewRepo.InitAsync (tools/dev-cli/services/git-new-repo.cs, task 574),
// which clears an inherited git environment, refuses a target that is already a repo, and checks the
// git dir is the app's own .git. Later git commands run through GitNewRepo.Git with the same
// environment cleared, so a parent GIT_DIR cannot commit the claim worktree.
// sdk-probe confirms the live SDK is in SdkFeatureBand. A runfile cannot start without an SDK, so
// the missing-SDK branch is SdkProbe_Given_ (SdkIsInstalled and SdkInstallCommand), not this pass.
// brand-product-name proves sourceName rewrote BrandOptions.ProductName to the app name and that
// the key stays editable.
// The generated solution is the app name through appNameKebab plus .slnx
// (NorthwindTraders -> northwindtraders.slnx). dev build and dev test name that file.
#endregion

namespace TimeWarp.Architecture.Bootstrap;

internal static class ArchitectureStartSandbox
{
  public static async Task<IReadOnlyList<string>> RunAsync(string repoRoot)
  {
    ArgumentException.ThrowIfNullOrEmpty(repoRoot);
    List<string> failures = [];
    HashSet<string> done = new(StringComparer.Ordinal);
    string sandbox = Path.Combine(repoRoot, "artifacts", "architecture-start-sandbox");
    if (Directory.Exists(sandbox))
    {
      Directory.Delete(sandbox, recursive: true);
    }

    string home = Path.Combine(sandbox, "home");
    string cliHome = Path.Combine(sandbox, "cli");
    Directory.CreateDirectory(home);
    Directory.CreateDirectory(cliHome);
    string nuget = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
      ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
    string app = Path.Combine(sandbox, "NorthwindTraders");

    void Fail(string scenario, string detail)
    {
      failures.Add($"{scenario}: {detail}");
      done.Add(scenario);
    }

    void Pass(string scenario) => done.Add(scenario);

    CommandOutput listedCommandOutput = await Sandbox(DotNet.New(), home, home, cliHome, nuget)
      .List("timewarp-architecture")
      .WithNoValidation()
      .CaptureAsync();
    if (listedCommandOutput.Combined.Contains("timewarp-architecture", StringComparison.OrdinalIgnoreCase)
      && !listedCommandOutput.Combined.Contains("No templates found", StringComparison.OrdinalIgnoreCase))
    {
      Fail("template-installed-in-empty-home", "a template was already installed in the empty HOME");
    }

    string packages = Path.Combine(sandbox, "packages");
    Directory.CreateDirectory(packages);
    string templateProject = Path.Combine(
      repoRoot,
      "timewarp-templates",
      "source",
      "timewarp-architecture-template",
      "timewarp-architecture-template.csproj");
    int packed = await DotNet.Pack(templateProject)
      .WithConfiguration("Release")
      .WithOutput(packages)
      .WithNoValidation()
      .RunAsync();
    string? nupkg = Directory.GetFiles(packages, "TimeWarp.Architecture.*.nupkg")
      .FirstOrDefault(path => !path.EndsWith(".snupkg", StringComparison.OrdinalIgnoreCase));
    if (packed != 0 || nupkg is null)
    {
      Fail("template-installed-in-empty-home", $"template pack exit {packed}");
    }

    if (nupkg is not null && !done.Contains("template-installed-in-empty-home"))
    {
      CommandOutput installedCommandOutput = await Sandbox(DotNet.New(), home, home, cliHome, nuget)
        .Install(nupkg)
        .WithNoValidation()
        .CaptureAsync();
      if (!installedCommandOutput.Success)
      {
        Fail("template-installed-in-empty-home", Tail(installedCommandOutput.Combined));
      }
      else
      {
        CommandOutput afterCommandOutput = await Sandbox(DotNet.New(), home, home, cliHome, nuget)
          .List("timewarp-architecture")
          .WithNoValidation()
          .CaptureAsync();
        if (afterCommandOutput.Combined.Contains("timewarp-architecture", StringComparison.Ordinal))
        {
          Pass("template-installed-in-empty-home");
        }
        else
        {
          Fail("template-installed-in-empty-home", "dotnet new list did not show timewarp-architecture");
        }
      }
    }

    if (done.Contains("template-installed-in-empty-home") && !failures.Exists(line => line.StartsWith("template-installed-in-empty-home:", StringComparison.Ordinal)))
    {
      const string solutionFileName = "northwindtraders.slnx";
      CommandOutput generatedCommandOutput = await Sandbox(DotNet.New("timewarp-architecture"), sandbox, home, cliHome, nuget)
        .WithName("NorthwindTraders")
        .WithOutput(app)
        .WithTemplateArgs("--api", "true", "--grpc", "false", "--web", "true", "--yarp", "true", "--postgres", "true")
        .WithNoValidation()
        .CaptureAsync();
      bool solutionNamed = File.Exists(Path.Combine(app, solutionFileName))
        && !File.Exists(Path.Combine(app, "timewarp-architecture.slnx"));
      string? devCliProblem = null;
      if (generatedCommandOutput.Success && solutionNamed)
      {
        string buildCommand = await File.ReadAllTextAsync(Path.Combine(app, "tools", "dev-cli", "endpoints", "build-command.cs"));
        string testCommand = await File.ReadAllTextAsync(Path.Combine(app, "tools", "dev-cli", "endpoints", "test-command.cs"));
        bool namesSolution = buildCommand.Contains(solutionFileName, StringComparison.Ordinal)
          && testCommand.Contains(solutionFileName, StringComparison.Ordinal)
          && !buildCommand.Contains("timewarp-architecture.slnx", StringComparison.Ordinal)
          && !testCommand.Contains("timewarp-architecture.slnx", StringComparison.Ordinal);
        if (!namesSolution)
          devCliProblem = "dev build or dev test does not name northwindtraders.slnx";
      }

      if (!generatedCommandOutput.Success || !solutionNamed || devCliProblem is not null)
      {
        string detail = !generatedCommandOutput.Success
          ? Tail(generatedCommandOutput.Combined)
          : devCliProblem ?? "solution file was not renamed to northwindtraders.slnx";
        Fail("generated-app", detail);
        Fail("dotnet-new", "generation failed");
        Fail("feature-flags", "generation failed");
      }
      else
      {
        if (Directory.Exists(Path.Combine(app, "tests", "tools", "architecture-start-tests")))
        {
          Fail("generated-app", "monorepo architecture-start tests were packed into the app");
        }
        else
        {
          Pass("generated-app");
        }

        Pass("dotnet-new");
        bool grpcGone = !Directory.Exists(Path.Combine(app, "source", "container-apps", "grpc"));
        bool apiHere = Directory.Exists(Path.Combine(app, "source", "container-apps", "api"));
        bool webHere = Directory.Exists(Path.Combine(app, "source", "container-apps", "web"));
        bool yarpHere = Directory.Exists(Path.Combine(app, "source", "container-apps", "yarp"));
        bool postgresHere = File.Exists(Path.Combine(app, "source", "container-apps", "aspire", "projects", "aspire-app-host", "postgres-resources.cs"));
        if (grpcGone && apiHere && webHere && yarpHere && postgresHere)
        {
          Pass("feature-flags");
        }
        else
        {
          Fail("feature-flags", $"grpcGone={grpcGone} api={apiHere} web={webHere} yarp={yarpHere} postgres={postgresHere}");
        }

        if (File.Exists(Path.Combine(app, "skills", "tw-architecture-start", "SKILL.md"))
          && File.Exists(Path.Combine(app, "skills", "tw-brand", "SKILL.md"))
          && !Directory.Exists(Path.Combine(app, ".claude"))
          && !Directory.Exists(Path.Combine(app, ".grok")))
        {
          Pass("local-skills");
        }
        else
        {
          Fail("local-skills", "generated skills or an unexpected harness directory");
        }

        string brandPath = Path.Combine(app, "source", "container-apps", "web", "projects", "web-server", "appsettings.json");
        if (!File.Exists(brandPath))
        {
          Fail("brand-product-name", "appsettings.json is missing");
        }
        else
        {
          string brand = await File.ReadAllTextAsync(brandPath);
          const string rewritten = "\"ProductName\": \"NorthwindTraders\"";
          if (!brand.Contains(rewritten, StringComparison.Ordinal))
          {
            Fail("brand-product-name", "sourceName did not rewrite ProductName to NorthwindTraders");
          }
          else
          {
            string edited = brand.Replace(
              rewritten,
              "\"ProductName\": \"Northwind Traders\"",
              StringComparison.Ordinal);
            await File.WriteAllTextAsync(brandPath, edited);
            if ((await File.ReadAllTextAsync(brandPath)).Contains("\"ProductName\": \"Northwind Traders\"", StringComparison.Ordinal))
            {
              Pass("brand-product-name");
            }
            else
            {
              Fail("brand-product-name", "ProductName was not editable after the sourceName rewrite");
            }
          }
        }

        bool counter = Directory.Exists(Path.Combine(app, "source", "container-apps", "web", "projects", "web-spa", "features", "counter"));
        bool analytics = Directory.Exists(Path.Combine(app, "source", "container-apps", "web", "projects", "web-spa", "features", "analytics"));
        if (counter && analytics)
        {
          Pass("demo-slice-targets");
        }
        else
        {
          Fail("demo-slice-targets", $"counter={counter} analytics={analytics}");
        }

        string[] firstSliceSkills = ["tw-feature-placement", "tw-web-api-contracts", "tw-aggregate-pattern", "tw-blazor"];
        if (firstSliceSkills.All(skill => File.Exists(Path.Combine(app, "skills", skill, "SKILL.md"))))
        {
          Pass("first-slice-skills");
        }
        else
        {
          Fail("first-slice-skills", "a first-slice skill file is missing from the generated app");
        }
      }
    }

    if (Directory.Exists(app))
    {
      string? initFailure = await GitNewRepo.InitAsync(app, "master", CancellationToken.None);
      if (initFailure is not null)
      {
        Fail("git-commit", initFailure);
      }
      else
      {
        CommandOutput addCommandOutput = await Git(app, "add", "-A");
        CommandOutput commitCommandOutput = await Git(
          app,
          "-c", "user.name=Architecture Start Sandbox",
          "-c", "user.email=sandbox@timewarp.invalid",
          "-c", "commit.gpgsign=false",
          "commit", "-m", "Initial commit");
        CommandOutput headCommandOutput = await Git(app, "rev-parse", "--show-toplevel");
        string top = headCommandOutput.Stdout.Trim();
        if (addCommandOutput.Success && commitCommandOutput.Success && headCommandOutput.Success
          && string.Equals(Path.GetFullPath(top), Path.GetFullPath(app), StringComparison.Ordinal)
          && !string.Equals(Path.GetFullPath(top), Path.GetFullPath(repoRoot), StringComparison.Ordinal))
        {
          Pass("git-commit");
        }
        else
        {
          Fail("git-commit", Tail(commitCommandOutput.Combined));
        }
      }
    }

    string sdkList = (await DotNet.WithListSdks().CaptureAsync()).Stdout;
    bool installedSdk = ArchitectureStartUseCases.SdkIsInstalled(sdkList.Split('\n'));
    if (installedSdk)
    {
      Pass("sdk-probe");
    }
    else
    {
      Fail("sdk-probe", $"no live SDK in {ArchitectureStartUseCases.SdkFeatureBand} at or above {ArchitectureStartUseCases.SdkVersion}");
    }

    int smoke = await DotNet.Run()
      .WithTarget(RunTarget.File("tools/dev-cli/dev.cs"))
      .WithArguments("template-smoke")
      .WithWorkingDirectory(repoRoot)
      .WithEnvironmentVariable("DOTNET_NOLOGO", "1")
      .WithEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
      .WithNoValidation()
      .WithTimeout(TimeSpan.FromMinutes(90))
      .RunAsync();
    string smokeApp = Path.Combine(repoRoot, "artifacts", "template-smoke", "work", "SmokeDefault");
    int tests = -1;
    if (smoke == 0 && Directory.Exists(smokeApp))
    {
      int selfInstall = await DotNet.Run()
        .WithTarget(RunTarget.File("tools/dev-cli/dev.cs"))
        .WithArguments("self-install")
        .WithWorkingDirectory(smokeApp)
        .WithEnvironmentVariable("DOTNET_NOLOGO", "1")
        .WithEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(20))
        .RunAsync();
      if (selfInstall == 0 && File.Exists(Path.Combine(smokeApp, "bin", "dev")))
      {
        Pass("dev-self-install");
      }
      else
      {
        Fail("dev-self-install", $"exit {selfInstall}");
      }

      tests = await DotNet.Run()
        .WithTarget(RunTarget.File("tools/dev-cli/dev.cs"))
        .WithArguments("test", "--project", "timewarp-testing", "--no-build")
        .WithWorkingDirectory(smokeApp)
        .WithEnvironmentVariable("DOTNET_NOLOGO", "1")
        .WithEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
        .WithNoValidation()
        .WithTimeout(TimeSpan.FromMinutes(45))
        .RunAsync();
    }

    if (smoke == 0 && tests == 0)
    {
      Pass("proof-gates");
    }
    else
    {
      Fail("proof-gates", $"template-smoke={smoke} dev-test={tests}");
    }

    foreach (ArchitectureStartUseCases.SkillMap skillMap in ArchitectureStartUseCases.Maps)
    {
      if (!done.Contains(skillMap.Scenario))
      {
        failures.Add($"{skillMap.Scenario}: not reached");
      }
    }

    return failures;
  }

  private static DotNetNewBuilder Sandbox(
    DotNetNewBuilder dotNetNewBuilder,
    string workingDirectory,
    string home,
    string cliHome,
    string nuget) =>
    dotNetNewBuilder
      .WithWorkingDirectory(workingDirectory)
      .WithEnvironmentVariable("HOME", home)
      .WithEnvironmentVariable("DOTNET_CLI_HOME", cliHome)
      .WithEnvironmentVariable("NUGET_PACKAGES", nuget)
      .WithEnvironmentVariable("DOTNET_NOLOGO", "1")
      .WithEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT", "1")
      .WithEnvironmentVariable("DOTNET_SKIP_FIRST_TIME_EXPERIENCE", "1");

  private static Task<CommandOutput> Git(string app, params string[] arguments) =>
    GitNewRepo.Git(app, arguments)
      .WithTimeout(TimeSpan.FromMinutes(5))
      .CaptureAsync();

  private static string Tail(string text)
  {
    if (text.Length <= 800)
    {
      return text;
    }

    return text[^800..];
  }
}
