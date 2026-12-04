#region Purpose
// Parses generated-app test output: strips ANSI and reads the Jaribu grand total.
#endregion
#region Design
// MTP total:/succeeded:/failed:/skipped: regexes live on JaribuAggregatorSummaryGate
// (compile-included by tests). The Total:/Passed: lines parsed here are Jaribu TerminalSink output
// from tier 2 (standalone runfile), where the LAST pair is the grand total.
#endregion

namespace DevCli.Services;

internal static partial class JaribuOutputParser
{
  [GeneratedRegex(@"\x1B\[[0-9;]*m")]
  private static partial Regex AnsiEscape();

  [GeneratedRegex(@"Total:\s*(\d+)")]
  private static partial Regex JaribuTotalLine();

  [GeneratedRegex(@"Passed:\s*(\d+)")]
  private static partial Regex JaribuPassedLine();

  public static string StripAnsi(string text) => AnsiEscape().Replace(text, "");

  public static bool TryParseJaribuGrandTotal(string plainOutput, out int total, out int passed)
  {
    total = 0;
    passed = 0;

    System.Text.RegularExpressions.MatchCollection totalMatchCollection = JaribuTotalLine().Matches(plainOutput);
    System.Text.RegularExpressions.MatchCollection passedMatchCollection = JaribuPassedLine().Matches(plainOutput);
    if (totalMatchCollection.Count == 0 || passedMatchCollection.Count == 0)
      return false;

    total = int.Parse(totalMatchCollection[^1].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    passed = int.Parse(passedMatchCollection[^1].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    return true;
  }
}
