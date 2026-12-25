#region Purpose
// Signal a stale write after authentication so the host can return a conflict problem.
#endregion

namespace TimeWarp.Architecture.Features;

public sealed class MergedAccountException : Exception
{
  public MergedAccountException() : base("The account has been merged. Sign in again to continue.") { }

  public MergedAccountException(string message) : base(message) { }

  public MergedAccountException(string message, Exception innerException) : base(message, innerException) { }
}
