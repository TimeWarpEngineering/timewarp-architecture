#region Purpose
// Which agent-plane operations the api-server metering seam records.
#endregion

#region Design
// Section "MeteringOptions". Operations lists [Operation] names (for example
// "weather-forecasts.list"); a request whose operation is not listed, or that has no [Operation],
// passes through the behavior untouched. Empty (the default) meters nothing. Pricing is not here:
// it belongs to the product's IUsageMeter (task 118).
#endregion

namespace TimeWarp.Architecture.Configuration;

public sealed class MeteringOptions
{
  public const string SectionName = "MeteringOptions";

  public List<string> Operations { get; set; } = [];
}
