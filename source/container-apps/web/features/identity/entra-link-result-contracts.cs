#region Purpose
// Fixed Settings destinations for Microsoft 365 browser navigation. Never put claims or proofs in URLs.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

public static class EntraLinkResult
{
  public const string Merge = "merge";
  public const string Failed = "failed";
  public const string Expired = "expired";
  public const string OwnerChanged = "ownerchanged";
  public const string Merged = "merged";
  public const string Locked = "locked";
  public const string AlreadyLinked = "alreadylinked";
  public const string Untrusted = "untrusted";
  public const string Revoked = "revoked";
  public const string Disabled = "disabled";
  public const string SessionChanged = "sessionchanged";

  public const string ConfirmPath = "/api/identity/entra/confirm-merge";
  public static string ProblemType(string reason) => $"urn:identity:link:{reason}";
  public static string SettingsPath(string reason) => $"/Settings?link={reason}";

  public static string? Message(string? reason) => reason switch
  {
    Expired => "This confirmation expired. Click Link Microsoft 365 again.",
    OwnerChanged => "The linked account changed. Check your accounts and click Link Microsoft 365 again.",
    Merged => "This account has been merged. Sign in to the surviving account and try again.",
    Locked => "That account is locked. Contact an administrator.",
    AlreadyLinked => "That Microsoft 365 account is already linked. Choose another account to link.",
    Untrusted => "This organization is not accepted. Choose another organization or contact an administrator.",
    Revoked => "That sign-in method was removed. Choose another Microsoft 365 account.",
    Disabled => "Microsoft 365 sign-in is disabled. Contact an administrator.",
    SessionChanged => "Your session changed. Sign in to the account you want to keep and click Link Microsoft 365 again.",
    Failed => "We could not link this account. Click Link Microsoft 365 again or contact an administrator.",
    _ => null
  };
}
