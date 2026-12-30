#region Purpose
// Browser session contracts for manual directory synchronization.
#endregion

namespace TimeWarp.Architecture.Features;

public enum DirectoryChange { New, Changed, Lock, Unlock, Skipped }

public static class MicrosoftAdministration
{
  public const string DirectoryRoute = "/admin/directory-sync";
  public sealed record Difference(string Label, string? Before = null, string? After = null, string? Note = null);

  public sealed record Row(Guid Key, DirectoryChange DirectoryChange, string? Name, string? Email, string Details,
    Difference[] Changes, string? Reason, bool Selected);

  public sealed record Run(DateTimeOffset At, string Administrator, string ActorId, string[] Created,
    string[] Updated, string[] Locked, string[] Unlocked, int Skipped, int Refused);

  public sealed record DirectoryData(string Token, Uri ConsentUri, string? Notice, string? Revision,
    Row[]? Rows, Run[] History, EntraAcceptedTenant? HomeEntraAcceptedTenant = null, bool PermissionMissing = false);
}
