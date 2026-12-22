#region Purpose
// Ask Tag state: whether pick mode is on, the elements attached to the next message (composer
// chips), and the ones already sent in the conversation.
#endregion

#region Design
// Task 346. Tag (StartPick) arms pick mode in ask-tag.ts, turns IsPicking on once it is armed
// (task 351), and waits for the answer; the chosen element
// becomes an AskTag chip (Choose runs the same Attach). Remove drops a chip before sending.
// MarkSent runs when a message carrying the chips is sent (AskTagChatClient): they move to Sent,
// which page_context.tags publishes so later turns can still refer to them. Attached and Sent
// are kept with the ConversationGeneration they belong to, so New conversation starts clean, and
// SessionChanged clears everything when the principal changes, so one user's tags never reach the
// next. Attach trusts nothing from the browser: every field is whitespace-squashed and capped, an
// element without a kind is refused, and a reference survives only when its prefix is in the
// generated ResourceReferenceRegistry and the user passes that type's list policy (an element
// for a resource the user cannot list is attached without the reference). The same chip
// (kind, label, reference) is kept once, newest last, and at most AttachedCap wait for a send.
// IsPickPending: A pick is arming or armed, so Tag cannot start another.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[StateAccess]
public sealed partial class AskTagState : State<AskTagState>
{
  public const int AttachedCap = 5;

  public const int SentCap = 20;

  public const int KindCap = 40;

  public const int LabelCap = 80;

  public const int TextCap = 300;

  public const int DataQaCap = 80;

  public const int LandmarkCap = 120;

  public const int RouteCap = 200;

  public const int ReferenceIdCap = 80;

  public bool IsPicking { get; private set; }

  public string? PickToken { get; private set; }

  public bool IsPickPending => PickToken is not null;

  public IReadOnlyList<AskTag> Attached { get; private set; } = [];

  public IReadOnlyList<AskTag> Sent { get; private set; } = [];

  public int Generation { get; private set; }

  public int NextId { get; private set; }

  public string SessionPrincipalId { get; private set; } = "";

  public IReadOnlyList<AskTag> AttachedFor(int conversationGeneration) =>
    Generation == conversationGeneration ? Attached : [];

  public IReadOnlyList<AskTag> SentFor(int conversationGeneration) =>
    Generation == conversationGeneration ? Sent : [];

  public AskTagState() { }

  public override void Initialize()
  {
    IsPicking = false;
    PickToken = null;
    Attached = [];
    Sent = [];
    Generation = 0;
    NextId = 0;
    SessionPrincipalId = "";
  }

  public static string Clean(string? text, int cap)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      return "";
    }

    string squashed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    return squashed.Length <= cap ? squashed : squashed[..cap];
  }

  public static async Task<AskTag?> DescribeAsync
  (
    int id,
    AskTagCandidate askTagCandidate,
    string route,
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService
  )
  {
    ArgumentNullException.ThrowIfNull(askTagCandidate);
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    string kind = Clean(askTagCandidate.Kind, KindCap);
    if (kind.Length == 0)
    {
      return null;
    }

    string text = Clean(askTagCandidate.Text, TextCap);
    string label = Clean(askTagCandidate.Label, LabelCap);
    if (label.Length == 0)
    {
      label = Clean(text, LabelCap);
    }

    string? dataQa = NullIfEmpty(Clean(askTagCandidate.DataQa, DataQaCap));
    string? landmark = NullIfEmpty(Clean(askTagCandidate.Landmark, LandmarkCap));
    ResourceReferenceItem? resourceReferenceItem = await ResolveReferenceAsync(askTagCandidate.Reference, label, userClaimsPrincipal, authorizationService);
    return new AskTag(id, kind, label, text, dataQa, landmark, Clean(route, RouteCap), resourceReferenceItem);
  }

  private static async Task<ResourceReferenceItem?> ResolveReferenceAsync
  (
    string? token,
    string label,
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService
  )
  {
    if (string.IsNullOrWhiteSpace(token) || !token.StartsWith('@', StringComparison.Ordinal))
    {
      return null;
    }

    int colon = token.IndexOf(':', StringComparison.Ordinal);
    if (colon < 2)
    {
      return null;
    }

    string prefix = token[1..colon];
    string id = token[(colon + 1)..];
    if (id.Length == 0 || id.Length > ReferenceIdCap || id.Any(char.IsWhiteSpace))
    {
      return null;
    }

    ResourceReferenceType? resourceReferenceType = ResourceReferenceRegistry.Find(prefix);
    if (resourceReferenceType is null || userClaimsPrincipal.Identity?.IsAuthenticated != true)
    {
      return null;
    }

    if (resourceReferenceType.Policy is not null && !(await authorizationService.AuthorizeAsync(userClaimsPrincipal, resourceReferenceType.Policy)).Succeeded)
    {
      return null;
    }

    return new ResourceReferenceItem(resourceReferenceType.Prefix, id, label, resourceReferenceType.IdTypeName);
  }

  private static string? NullIfEmpty(string text) => text.Length == 0 ? null : text;

  private void Attach(AskTag askTag, int conversationGeneration)
  {
    Rebase(conversationGeneration);
    List<AskTag> attached = [.. Attached];
    attached.RemoveAll
    (
      existingAskTag => existingAskTag.ChipText == askTag.ChipText && existingAskTag.ResourceReferenceItem?.Token == askTag.ResourceReferenceItem?.Token
    );
    attached.Add(askTag);
    if (attached.Count > AttachedCap)
    {
      attached.RemoveRange(0, attached.Count - AttachedCap);
    }

    Attached = attached;
  }

  private void Rebase(int conversationGeneration)
  {
    if (Generation == conversationGeneration)
    {
      return;
    }

    Generation = conversationGeneration;
    Attached = [];
    Sent = [];
  }

  private static async Task AttachAsync
  (
    Func<AskTagState> state,
    int conversationGeneration,
    AskTagCandidate askTagCandidate,
    string route,
    AuthenticationStateProvider authenticationStateProvider,
    IAuthorizationService authorizationService
  )
  {
    int id = state().NextId;
    state().NextId = id + 1;
#pragma warning disable BL0013
    AuthenticationState authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
    AskTag? askTag = await DescribeAsync(id, askTagCandidate, route, authenticationState.User, authorizationService);
    if (askTag is not null)
    {
      state().Attach(askTag, conversationGeneration);
    }
  }
}
