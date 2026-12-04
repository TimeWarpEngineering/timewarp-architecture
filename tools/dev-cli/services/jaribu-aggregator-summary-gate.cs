#region Purpose
// Pure MTP aggregator-summary parse and pass/fail decision for template-smoke tier 3.
#endregion

#region Design
// Kept free of Amuru/Terminal so tests/tools/dev-cli-tests can Compile-include this file.
// Gate is "the generated aggregator's suite ran and discovered tests, and nothing failed":
// exit 0 is a harness precondition; failed == 0 (failed: line required); total > 0;
// total == succeeded + skipped (skipped: missing means 0). Unparsable summary fails
// so a silent zero-discovery cannot pass. No per-family floor — a count nobody wants
// to maintain (task 228). MTP host lines are lowercase (total:/succeeded:/failed:/skipped:);
// regexes are IgnoreCase and also accept the compact `Test summary: total: N, failed: …` form.
#endregion

namespace DevCli.Services;

internal readonly record struct MtpSummary(int Total, int Succeeded, int Failed, int Skipped);

internal enum AggregatorSummaryVerdict
{
  Pass,
  FailUnparsable,
  FailHasFailures,
  FailZeroTotal,
  FailTotalMismatch,
}

internal readonly record struct AggregatorSummaryDecision(
  AggregatorSummaryVerdict AggregatorSummaryVerdict,
  string Message)
{
  internal bool Passed => AggregatorSummaryVerdict is AggregatorSummaryVerdict.Pass;
}

internal static partial class JaribuAggregatorSummaryGate
{
  [GeneratedRegex(
    @"(?:^\s*total:\s*(\d+)\s*$|Test summary:\s*total:\s*(\d+))",
    RegexOptions.Multiline | RegexOptions.IgnoreCase)]
  private static partial Regex MtpTotalLine();

  [GeneratedRegex(
    @"(?:^\s*succeeded:\s*(\d+)\s*$|Test summary:.*?succeeded:\s*(\d+))",
    RegexOptions.Multiline | RegexOptions.IgnoreCase)]
  private static partial Regex MtpSucceededLine();

  [GeneratedRegex(
    @"(?:^\s*failed:\s*(\d+)\s*$|Test summary:.*?failed:\s*(\d+))",
    RegexOptions.Multiline | RegexOptions.IgnoreCase)]
  private static partial Regex MtpFailedLine();

  [GeneratedRegex(
    @"(?:^\s*skipped:\s*(\d+)\s*$|Test summary:.*?skipped:\s*(\d+))",
    RegexOptions.Multiline | RegexOptions.IgnoreCase)]
  private static partial Regex MtpSkippedLine();

  internal static bool TryParseMtpSummary(string plainOutput, out MtpSummary mtpSummary)
  {
    mtpSummary = default;

    MatchCollection totalMatchCollection = MtpTotalLine().Matches(plainOutput);
    MatchCollection succeededMatchCollection = MtpSucceededLine().Matches(plainOutput);
    MatchCollection failedMatchCollection = MtpFailedLine().Matches(plainOutput);
    if (totalMatchCollection.Count == 0 || succeededMatchCollection.Count == 0 || failedMatchCollection.Count == 0)
      return false;

    int total = ParseFirstCapturingGroup(totalMatchCollection[^1]);
    int succeeded = ParseFirstCapturingGroup(succeededMatchCollection[^1]);
    int failed = ParseFirstCapturingGroup(failedMatchCollection[^1]);
    int skipped = 0;
    MatchCollection skippedMatchCollection = MtpSkippedLine().Matches(plainOutput);
    if (skippedMatchCollection.Count > 0)
      skipped = ParseFirstCapturingGroup(skippedMatchCollection[^1]);

    mtpSummary = new MtpSummary(total, succeeded, failed, skipped);
    return true;
  }

  internal static AggregatorSummaryDecision Decide(MtpSummary? mtpSummary)
  {
    if (mtpSummary is not { } summaryMtpSummary)
    {
      return new AggregatorSummaryDecision(
        AggregatorSummaryVerdict.FailUnparsable,
        "MTP summary could not be parsed (aggregator may have discovered zero tests)");
    }

    if (summaryMtpSummary.Failed != 0)
    {
      return new AggregatorSummaryDecision(
        AggregatorSummaryVerdict.FailHasFailures,
        $"aggregator reported failed={summaryMtpSummary.Failed}");
    }

    if (summaryMtpSummary.Total == 0)
    {
      return new AggregatorSummaryDecision(
        AggregatorSummaryVerdict.FailZeroTotal,
        "aggregator reported total=0 (silent zero-discovery)");
    }

    if (summaryMtpSummary.Total != summaryMtpSummary.Succeeded + summaryMtpSummary.Skipped)
    {
      return new AggregatorSummaryDecision(
        AggregatorSummaryVerdict.FailTotalMismatch,
        $"total {summaryMtpSummary.Total} != succeeded {summaryMtpSummary.Succeeded} + skipped {summaryMtpSummary.Skipped}");
    }

    return new AggregatorSummaryDecision(AggregatorSummaryVerdict.Pass, string.Empty);
  }

  private static int ParseFirstCapturingGroup(Match match)
  {
    for (int i = 1; i < match.Groups.Count; i++)
    {
      if (match.Groups[i].Success)
        return int.Parse(match.Groups[i].Value, CultureInfo.InvariantCulture);
    }

    throw new InvalidOperationException("MTP summary regex matched without a capturing group.");
  }
}
