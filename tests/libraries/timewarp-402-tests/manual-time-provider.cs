#region Purpose
// TimeProvider double whose clock the test sets, for challenge expiry and issue-time checks.
#endregion

namespace TimeWarp.X402.TestSupport;

internal sealed class ManualTimeProvider : TimeProvider
{
  public ManualTimeProvider(DateTimeOffset utcNow)
  {
    UtcNow = utcNow;
  }

  public DateTimeOffset UtcNow { get; set; }

  public override DateTimeOffset GetUtcNow() => UtcNow;
}
