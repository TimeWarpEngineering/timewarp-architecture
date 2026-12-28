#region Purpose
// Read the operator's current publish parameters, excluding Aspire's saved deployment state.
#endregion

#region Design
// Aspire appends saved deployment state as a JSON stream after current configuration.
// A stale host would bind a name that dev deploy did not check or provision this time.
#endregion

namespace TimeWarp.Architecture.Aspire;

internal static class PublishParameter
{
  internal static string Read(IDistributedApplicationBuilder distributedApplicationBuilder, string name, string fallback = "")
  {
    var configurationRoot = (Microsoft.Extensions.Configuration.IConfigurationRoot)distributedApplicationBuilder.Configuration;
    foreach (Microsoft.Extensions.Configuration.IConfigurationProvider configurationProvider in configurationRoot.Providers.Reverse())
    {
      if (configurationProvider is not Microsoft.Extensions.Configuration.Json.JsonStreamConfigurationProvider
        && configurationProvider.TryGet($"Parameters:{name}", out string? value))
      {
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
      }
    }

    return fallback;
  }
}
