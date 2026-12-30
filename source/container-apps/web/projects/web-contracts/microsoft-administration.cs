#region Purpose
// Browser session contracts for manual directory synchronization and delegated registration setup.
#endregion

namespace TimeWarp.Architecture.Features;

[JsonConverter(typeof(JsonStringEnumConverter<GuideAction>))]
public enum GuideAction
{
  [JsonStringEnumMemberName("none")] None,
  [JsonStringEnumMemberName("discover")] Discover,
  [JsonStringEnumMemberName("confirm")] Confirm,
  [JsonStringEnumMemberName("plan")] Plan,
  [JsonStringEnumMemberName("apply")] Apply
}

public enum DirectoryChange { New, Changed, Lock, Unlock, Skipped }

public static class MicrosoftAdministration
{
  public const string DirectoryRoute = "/admin/directory-sync";
  public const string GuidePath = "/admin/entra-provisioning";
  public const string ProtocolPath = GuidePath + "/protocol";
  public const string GuideUrl = GuidePath + "?guide=";

  public sealed record Difference(string Label, string? Before = null, string? After = null, string? Note = null);

  public sealed record Row(Guid Key, DirectoryChange DirectoryChange, string? Name, string? Email, string Details,
    Difference[] Changes, string? Reason, bool Selected);

  public sealed record Run(DateTimeOffset At, string Administrator, string ActorId, string[] Created,
    string[] Updated, string[] Locked, string[] Unlocked, int Skipped, int Refused);

  public sealed record DirectoryData(string Token, Uri ConsentUri, string? Notice, string? Revision,
    Row[]? Rows, Run[] History, EntraAcceptedTenant? HomeEntraAcceptedTenant = null);

  public sealed record Plan(string Action, string? Client, string Audience, string Callback,
    string Operation, bool CreatePrincipal, bool AddPassword, string Revision, bool CanApply);

  public sealed record GuideData(string Token, string? Status, string Client, string ClientSource,
    string Authority, string AuthoritySource, string Home, string? Mode, string Tenants,
    string Message, string? Instruction, [property: JsonPropertyName("action")] GuideAction GuideAction, bool RequiresReconciliation, Plan? Plan, EntraAcceptedTenant? HomeEntraAcceptedTenant = null,
    EntraAcceptedTenant[]? AcceptedOrganizations = null, bool WorkAccounts = false, EntraAcceptedTenant? SignInHomeEntraAcceptedTenant = null);
}
