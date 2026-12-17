#region Purpose
// Default IUsageMeter: records nothing until a product registers its own meter.
#endregion

#region Design
// Registered with TryAddSingleton in MeteringModule, so a product's meter registered earlier or
// later (with Replace) wins. It has no state and no logging: the template ships the seam, not a
// policy.
#endregion

namespace TimeWarp.Architecture.Api.Server;

internal sealed class NoOpUsageMeter : IUsageMeter
{
  public ValueTask RecordAsync(MeteredCall meteredCall, CancellationToken cancellationToken) => ValueTask.CompletedTask;
}
