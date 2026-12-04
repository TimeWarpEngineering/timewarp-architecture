#region Purpose
// Single resolved in-proc test port set (web / web-http / api / yarp) for HostGraphFactory.
#endregion

#region Design
// One base port plus fixed offsets: web = base, web-http = +1, api = +255, yarp = +1443, and
// yarp-http is the next port (+1444). A single env var keeps the spread without four overrides.
// Base precedence, resolved once per process (Lazy):
// 1. TIMEWARP_TEST_PORT_BASE set → that port, exactly (Override).
// 2. Otherwise derive from the checkout root — the nearest directory holding a *.slnx — with a
// stable FNV-1a hash of the normalized absolute path (Derived). Bases land in
// [DerivedRangeStart, DerivedRangeEnd) on DerivedStep boundaries, so two different bases never
// share a port (step ≥ the 1444 spread) and the whole set stays below 32768, clear of the
// 7000-range defaults other tools pick and of every default ephemeral range (Linux
// 32768–60999, Windows and macOS 49152+). The ring once reached 40000 for 13 slots;
// under parallel `dev test` a worker on base 35000 lost [::1]:35000 to a socket the OS handed
// a concurrent AppHost run. Only 8 slots fit below 32768, and that is the price of ports no
// other process is given at random.
// 3. No *.slnx found → LegacyBase 7000 (Fallback).
// Why per checkout: parallel workers each run `dev test` in their own worktree; a fixed 7000 made
// two worktrees collide. Different checkouts get different bases (8 slots — not a guarantee, so
// HostGraphFactory.EnsurePortIsFree fails loudly with Describe() and the override variable rather
// than silently moving a port that child processes must agree on).
// Root search starts at the runfile's source directory (EntryPointFileDirectoryPath — Jaribu
// runfiles build under the runfile cache, not the checkout), then AppContext.BaseDirectory
// (project builds under the repo's bin/artifacts), then the current directory. The derivation
// lives here, not in `dev test`, so plain `dotnet test`/`dotnet run` and runfiles get it too.
// `dev test` and template-smoke compile this file in (tools/dev-cli/Directory.Build.props) and
// export the resolved base to every child, so one source decides the number.
// The class and BaseSource stay public: other assemblies call them. This file opts out of CA1515
// because that dev CLI compile is an application. A library compile does not report CA1515.
// No ganda dependency: the hash is self-contained (ganda is private).
// URL properties stay strings (CA1056 suppressed) — Kestrel UseUrls and YARP DestinationConfig.Address
// take strings; matches the prior const string WebHostUrl surface.
#endregion

namespace TimeWarp.Architecture.Testing;

public static class InProcTestPorts
{
  public const string EnvironmentVariableName = "TIMEWARP_TEST_PORT_BASE";

  public const int LegacyBase = 7000;

  public const int DerivedRangeStart = 20000;

  public const int DerivedRangeEnd = 32768;

  public const int DerivedStep = 1500;

  public const int PortSpan = YarpOffset + 1;

  public const int DerivedSlotCount = ((DerivedRangeEnd - 1 - PortSpan - DerivedRangeStart) / DerivedStep) + 1;

  private const int WebHttpOffset = 1;
  private const int ApiOffset = 255;
  private const int YarpOffset = 1443;

  private static readonly Lazy<ResolvedPorts> ResolvedLazy =
    new(Resolve, LazyThreadSafetyMode.ExecutionAndPublication);

  public enum BaseSource
  {
    Override,

    Derived,

    Fallback,
  }

  public static int BasePort => ResolvedLazy.Value.WebPort;

  public static BaseSource SourceBaseSource => ResolvedLazy.Value.BaseSource;

  public static string? CheckoutRoot => ResolvedLazy.Value.CheckoutRoot;

  public static int WebPort => ResolvedLazy.Value.WebPort;

  public static int WebHttpPort => ResolvedLazy.Value.WebHttpPort;

  public static int ApiPort => ResolvedLazy.Value.ApiPort;

  public static int YarpPort => ResolvedLazy.Value.YarpPort;

  public static int YarpHttpPort => YarpPort + 1;

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "Kestrel UseUrls and YARP DestinationConfig.Address take strings.")]
  public static string WebHostUrl => $"https://localhost:{WebPort}";

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "Kestrel UseUrls and YARP DestinationConfig.Address take strings.")]
  public static string WebHttpUrl => $"http://localhost:{WebHttpPort}";

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "Kestrel UseUrls and YARP DestinationConfig.Address take strings.")]
  public static string ApiHostUrl => $"https://localhost:{ApiPort}";

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "Kestrel UseUrls and YARP DestinationConfig.Address take strings.")]
  public static string YarpHostUrl => $"https://localhost:{YarpPort}";

  [SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "Kestrel UseUrls and YARP DestinationConfig.Address take strings.")]
  public static string YarpHttpUrl => $"http://localhost:{YarpHttpPort}";

  public static string Describe() =>
    Describe(ResolvedLazy.Value.WebPort, ResolvedLazy.Value.BaseSource, ResolvedLazy.Value.CheckoutRoot);

  public static string Describe(int basePort, BaseSource baseSource, string? checkoutRoot) => baseSource switch
  {
    BaseSource.Override when checkoutRoot is not null =>
      $"base {basePort} from {EnvironmentVariableName} (checkout {checkoutRoot} would derive {DeriveBase(checkoutRoot)}; " +
      "`dev test` sets the variable for its children)",
    BaseSource.Override => $"base {basePort} from {EnvironmentVariableName}",
    BaseSource.Derived =>
      $"base {basePort} derived from checkout {checkoutRoot} (set {EnvironmentVariableName} to override)",
    BaseSource.Fallback =>
      $"base {basePort} (no *.slnx checkout root found; set {EnvironmentVariableName} to override)",
    _ => throw new ArgumentOutOfRangeException(nameof(baseSource), baseSource, null),
  };

  public static (int BasePort, BaseSource Source) ResolveBase(string? overrideValue, string? checkoutRoot)
  {
    if (!string.IsNullOrWhiteSpace(overrideValue))
    {
      if (!int.TryParse(overrideValue, out int basePort) || basePort is < 1 or > 65535 - PortSpan)
      {
        throw new InvalidOperationException(
          $"{EnvironmentVariableName} must be an integer port in [1, {65535 - PortSpan}] " +
          $"(got '{overrideValue}'); yarp uses base+{YarpOffset} and the next port.");
      }

      return (basePort, BaseSource.Override);
    }

    return checkoutRoot is null
      ? (LegacyBase, BaseSource.Fallback)
      : (DeriveBase(checkoutRoot), BaseSource.Derived);
  }

  public static int DeriveBase(string checkoutRoot)
  {
    string normalized = Path.GetFullPath(checkoutRoot)
      .Replace('\\', '/')
      .TrimEnd('/');
    if (OperatingSystem.IsWindows())
      normalized = normalized.ToUpperInvariant();

    uint hash = 2166136261;
    foreach (byte b in Encoding.UTF8.GetBytes(normalized))
    {
      hash ^= b;
      hash *= 16777619;
    }

    return DerivedRangeStart + ((int)(hash % DerivedSlotCount) * DerivedStep);
  }

  public static int NextDerivedBase(int basePort)
  {
    int slot = (basePort - DerivedRangeStart) / DerivedStep;
    return DerivedRangeStart + (((slot + 1) % DerivedSlotCount) * DerivedStep);
  }

  public static string? FindCheckoutRoot(IEnumerable<string?> startDirectories)
  {
    ArgumentNullException.ThrowIfNull(startDirectories);
    foreach (string? start in startDirectories)
    {
      if (string.IsNullOrWhiteSpace(start))
        continue;

      DirectoryInfo? directoryInfo = new(Path.GetFullPath(start));
      while (directoryInfo is not null)
      {
        if (directoryInfo.Exists && directoryInfo.EnumerateFiles("*.slnx").Any())
          return directoryInfo.FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        directoryInfo = directoryInfo.Parent;
      }
    }

    return null;
  }

  private static ResolvedPorts Resolve()
  {
    string? raw = Environment.GetEnvironmentVariable(EnvironmentVariableName);
    string? checkoutRoot = FindCheckoutRoot(
      [
        AppContext.GetData("EntryPointFileDirectoryPath") as string,
        AppContext.BaseDirectory,
        Environment.CurrentDirectory,
      ]);

    (int basePort, BaseSource baseSource) = ResolveBase(raw, checkoutRoot);

    return new ResolvedPorts(
      basePort,
      basePort + WebHttpOffset,
      basePort + ApiOffset,
      basePort + YarpOffset,
      baseSource,
      checkoutRoot);
  }

  private readonly record struct ResolvedPorts(
    int WebPort,
    int WebHttpPort,
    int ApiPort,
    int YarpPort,
    BaseSource BaseSource,
    string? CheckoutRoot);
}
