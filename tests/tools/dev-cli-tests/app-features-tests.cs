#region Purpose
// Pins the dev CLI's feature checks: each marker is a path template.json removes with its flag off,
// any other exclude covering a marker is conditioned only on the feature's own or a required flag,
// this repository has every feature, a missing required feature is named first, and the refusal
// names the verb, the flag and the marker.
#endregion

#region Design
// EachMarker_Should_BeRemovedOnlyByItsOwnOrARequiredFlag: A marker another flag also removes would make the refusal name the wrong flag, unless the feature declares that flag in Requires (checked first).
#endregion

namespace AppFeatures_;

internal class Markers_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Markers_Given_>();

  public static Task EachMarker_Should_BeRemovedByItsFlagOff()
  {
    using var jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), ".template.config", "template.json")));
    JsonElement[] modifiers =
      [.. jsonDocument.RootElement.GetProperty("sources").EnumerateArray().SelectMany(source => source.GetProperty("modifiers").EnumerateArray())];

    foreach (AppFeature appFeature in new[] { AppFeatures.WebAppFeature, AppFeatures.YarpAppFeature, AppFeatures.PostgresAppFeature })
    {
      string[] excludes =
      [
        .. modifiers
          .Where(modifier => modifier.GetProperty("condition").GetString() == $"(!{appFeature.Flag})")
          .SelectMany(modifier => modifier.GetProperty("exclude").EnumerateArray())
          .Select(entry => entry.GetString() ?? ""),
      ];

      excludes.Any(exclude => Covers(exclude, appFeature.MarkerPath)).ShouldBeTrue(appFeature.Flag);
    }

    return Task.CompletedTask;
  }

  public static Task EachMarker_Should_BeRemovedOnlyByItsOwnOrARequiredFlag()
  {
    using var jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), ".template.config", "template.json")));
    JsonElement[] modifiers =
      [.. jsonDocument.RootElement.GetProperty("sources").EnumerateArray().SelectMany(source => source.GetProperty("modifiers").EnumerateArray())];

    foreach (AppFeature appFeature in new[] { AppFeatures.WebAppFeature, AppFeatures.YarpAppFeature, AppFeatures.PostgresAppFeature })
    {
      HashSet<string> allowed = [];
      for (AppFeature? currentAppFeature = appFeature; currentAppFeature is not null; currentAppFeature = currentAppFeature.RequiresAppFeature)
      {
        allowed.Add(currentAppFeature.Flag);
      }

      foreach (JsonElement modifier in modifiers)
      {
        if (!modifier.TryGetProperty("exclude", out JsonElement exclude)) continue;
        if (!exclude.EnumerateArray().Any(entry => Covers(entry.GetString() ?? "", appFeature.MarkerPath))) continue;

        string condition = modifier.GetProperty("condition").GetString() ?? "";
        string[] flags =
          [
            .. condition.Split(['(', ')', '|', '&', ' '], StringSplitOptions.RemoveEmptyEntries)
              .Where(token => token.StartsWith('!', StringComparison.Ordinal))
              .Select(token => token[1..]),
          ];

        flags.ShouldNotBeEmpty($"{appFeature.Flag}: {condition}");
        flags.ShouldAllBe(flag => allowed.Contains(flag), $"{appFeature.Flag} marker is also removed by {condition}");
      }
    }

    return Task.CompletedTask;
  }

  public static Task MissingRequiredFeature_Should_BeNamedFirst()
  {
    string root = Directory.CreateTempSubdirectory("app-features-").FullName;
    try
    {
      AppFeatures.FirstMissing(root, AppFeatures.PostgresAppFeature).ShouldBe(AppFeatures.WebAppFeature);

      Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, AppFeatures.WebAppFeature.MarkerPath))!);
      File.WriteAllText(Path.Combine(root, AppFeatures.WebAppFeature.MarkerPath), "");
      AppFeatures.FirstMissing(root, AppFeatures.PostgresAppFeature).ShouldBe(AppFeatures.PostgresAppFeature);

      string marker = Path.Combine(root, AppFeatures.PostgresAppFeature.MarkerPath);
      Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
      File.WriteAllText(marker, "");
      AppFeatures.HasMigrationHistory(root).ShouldBeFalse();
      AppFeatures.FirstMissing(root, AppFeatures.PostgresAppFeature).ShouldBeNull();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task TemplateRepository_Should_HaveEveryFeature()
  {
    string root = RepoRoot();
    AppFeatures.IsPresent(root, AppFeatures.WebAppFeature).ShouldBeTrue();
    AppFeatures.IsPresent(root, AppFeatures.YarpAppFeature).ShouldBeTrue();
    AppFeatures.IsPresent(root, AppFeatures.PostgresAppFeature).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task PostgresBeforeInit_Should_HaveFeatureWithoutHistory()
  {
    string root = Directory.CreateTempSubdirectory("app-features-").FullName;
    try
    {
      string marker = Path.Combine(root, AppFeatures.PostgresAppFeature.MarkerPath);
      Directory.CreateDirectory(Path.GetDirectoryName(marker)!);
      File.WriteAllText(marker, "");
      AppFeatures.IsPresent(root, AppFeatures.PostgresAppFeature).ShouldBeTrue();
      AppFeatures.HasMigrationHistory(root).ShouldBeFalse();
      string directory = Directory.CreateDirectory(Path.Combine(root, AppFeatures.MigrationsDirectory)).FullName;
      File.WriteAllText(Path.Combine(directory, AppFeatures.SnapshotFileName), "");
      AppFeatures.HasMigrationHistory(root).ShouldBeFalse();
      File.WriteAllText(Path.Combine(directory, "20261223000000_Initial.cs"), "");
      AppFeatures.HasMigrationHistory(root).ShouldBeTrue();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task EmptyCheckout_Should_HaveNoFeature()
  {
    string root = Directory.CreateTempSubdirectory("app-features-").FullName;
    try
    {
      AppFeatures.IsPresent(root, AppFeatures.WebAppFeature).ShouldBeFalse();
      AppFeatures.IsPresent(root, AppFeatures.YarpAppFeature).ShouldBeFalse();
      AppFeatures.IsPresent(root, AppFeatures.PostgresAppFeature).ShouldBeFalse();
    }
    finally
    {
      Directory.Delete(root, recursive: true);
    }

    return Task.CompletedTask;
  }

  public static Task MissingMessage_Should_NameVerbFlagAndMarker()
  {
    string message = AppFeatures.MissingMessage("dev open", AppFeatures.YarpAppFeature);

    message.ShouldStartWith("dev open needs the yarp feature.");
    message.ShouldContain(AppFeatures.YarpAppFeature.MarkerPath);
    message.ShouldContain("--yarp false");
    return Task.CompletedTask;
  }

  private static bool Covers(string exclude, string path) =>
    exclude == path
    || (exclude.EndsWith("/**", StringComparison.Ordinal) &&
      (path == exclude[..^3] || path.StartsWith(exclude[..^2], StringComparison.Ordinal)));

  private static string RepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null && !Path.Exists(Path.Combine(directoryInfo.FullName, ".git")))
    {
      directoryInfo = directoryInfo.Parent;
    }

    return directoryInfo.ShouldNotBeNull().FullName;
  }
}
