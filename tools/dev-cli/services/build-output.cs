#region Purpose
// Output rules for `dev build` and `dev test`: whether tool output is streamed or only logged, the
// full-log path, the lines worth printing from a failed step, and the one verdict line both
// commands end with.
#endregion

#region Design
// Short by default, so agents have no reason to pipe `dev build` or `dev test` through grep, tail,
// or head (that hides the result and the exit code, and the agent then runs the build again).
// Every tool output goes to the full log (DevLog) whether it passes or fails; the terminal gets the
// step lines, the error lines of a failed build step, the failure blocks of a failed test run, and
// the verdict. --verbose streams tool output live as well (Stream); --quiet names the default and
// is kept so older callers still parse. When both are passed, --verbose wins.
// Verdict shape, one for both verbs and both outcomes, matched by VerdictPattern:
//   dev <verb>: <PASS|FAIL> <counts> in <seconds>s; full log: <path>
// Build counts are `N Error(s), N Warning(s)`, MSBuild's own words, so a filter written for MSBuild
// output (Warning\(s\)|Error\(s\)) still finds the verdict. Test counts are test runs (a project,
// a project filtered to one class, or a runfile): `N passed, N failed`.
// Where the long output came from: MSBuild's per-project `name -> path.dll` lines, the TypeScript
// compiler's `TSFILE:` lines (Microsoft.TypeScript.MSBuild runs tsc --listEmittedFiles and reads
// those lines to track emitted files, so they cannot be removed at the source), the MSBuild summary
// that repeats every error, and the whole MTP output of each test run. All of it stays in the log.
// ErrorLines: an MSBuild diagnostic carries `: error ` (`file(l,c): error ID: text [project]`,
// `MSBUILD : error MSB1009: ...`); the summary repeats each one, so lines are de-duplicated.
// FailureLines: MTP prints `failed <test> (<time>)`, the message, then `from <assembly>` and the
// message again with the stack. Keep the first message and only stack frames that name a source
// line. When neither shape is found (a crash, a runfile's own report), print the last TailLines
// lines so no failure is silent.
// DevCliRunfile is the dev CLI entry point `dev build` compiles last. It is a .NET file-based app,
// not in the .slnx. Template smoke reads the same constant.
// Pure rules (no Amuru, no terminal, no file IO), so dev-cli-tests Compile-include this file.
#endregion

namespace DevCli.Services;

internal enum BuildOutputMode
{
  Capture,

  Stream,
}

internal static class BuildOutput
{
  internal const string DevCliRunfile = "tools/dev-cli/dev.cs";

  internal const string DevCliStepText = $"Building {DevCliRunfile} (dev CLI runfile, Release, no NativeAOT link)...";

  internal const string LogDirectory = "artifacts/dev-logs";

  internal const string VerdictPattern = @"^dev (build|test): (PASS|FAIL) .+ in \d+\.\ds; full log: .+$";

  internal const int TailLines = 40;

  internal static BuildOutputMode Select(bool verbose, bool quiet)
  {
    _ = quiet;
    return verbose ? BuildOutputMode.Stream : BuildOutputMode.Capture;
  }

  internal static string LogPath(string repoRoot, string verb) =>
    Path.Combine(repoRoot, LogDirectory, $"{verb}.log");

  internal static string BuildVerdict(bool passed, int errors, int warnings, TimeSpan elapsed, string logPath) =>
    Verdict("build", passed, $"{errors} Error(s), {warnings} Warning(s)", elapsed, logPath);

  internal static string TestVerdict(bool passed, int passedRuns, int failedRuns, TimeSpan elapsed, string logPath) =>
    Verdict("test", passed, $"{passedRuns} passed, {failedRuns} failed", elapsed, logPath);

  internal static string[] ErrorLines(string output) => DiagnosticLines(output, ": error ");

  internal static string[] WarningLines(string output) => DiagnosticLines(output, ": warning ");

  internal static string[] FailedStepLines(string output)
  {
    string[] errorLines = ErrorLines(output);
    return errorLines.Length > 0 ? errorLines : Tail(output.ReplaceLineEndings("\n").Split('\n'), TailLines);
  }

  internal static string[] FailureLines(string output)
  {
    string[] lines = output.ReplaceLineEndings("\n").Split('\n');
    List<string> kept = [];
    bool inBlock = false;
    bool pastFrom = false;
    foreach (string line in lines)
    {
      if (line.StartsWith("failed ", StringComparison.Ordinal))
      {
        kept.Add(line);
        inBlock = true;
        pastFrom = false;
      }
      else if (inBlock && EndsFailureBlock(line))
      {
        inBlock = false;
      }
      else if (inBlock && line.StartsWith("  from ", StringComparison.Ordinal))
      {
        pastFrom = true;
      }
      else if (inBlock && (!pastFrom || IsSourceFrame(line)))
      {
        kept.Add(line);
      }
    }

    return kept.Count > 0 ? [.. kept] : Tail(lines, TailLines);
  }

  internal static string[] Tail(string[] lines, int count)
  {
    string[] trimmed = [.. lines.Reverse().SkipWhile(string.IsNullOrWhiteSpace).Reverse()];
    return trimmed.Length <= count ? trimmed : trimmed[^count..];
  }

  private static string Verdict(string verb, bool passed, string counts, TimeSpan elapsed, string logPath)
  {
    string seconds = elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
    return $"dev {verb}: {(passed ? "PASS" : "FAIL")} {counts} in {seconds}s; full log: {logPath}";
  }

  private static string[] DiagnosticLines(string output, string marker) =>
    [.. output.ReplaceLineEndings("\n").Split('\n')
      .Where(line => line.Contains(marker, StringComparison.Ordinal))
      .Select(line => line.Trim())
      .Distinct(StringComparer.Ordinal)];

  private static bool EndsFailureBlock(string line) =>
    line.Length == 0
    || line.Contains(" failed with ", StringComparison.Ordinal)
    || line.StartsWith("Exit code:", StringComparison.Ordinal)
    || line.StartsWith("Test run summary", StringComparison.Ordinal);

  private static bool IsSourceFrame(string line)
  {
    string trimmed = line.TrimStart();
    return trimmed.StartsWith("at ", StringComparison.Ordinal)
      && trimmed.Contains(" in ", StringComparison.Ordinal)
      && char.IsDigit(trimmed[^1]);
  }
}
