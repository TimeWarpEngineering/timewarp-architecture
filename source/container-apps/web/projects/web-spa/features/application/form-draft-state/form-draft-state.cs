#region Purpose
// Non-secret form working copies for this browser tab, reloaded from session storage.
#endregion

#region Design
// Task 544, RFC 541 decision 3. Contract states stay server snapshots. This state holds
// draft JSON by form key, the server baseline that JSON was taken from, and the principal
// id. [PersistentState] is TimeWarp.Features.Persistence.PersistentStateAttribute. Plus's
// post-processor aliases that same type. web-spa also imports
// Microsoft.AspNetCore.Components, whose PersistentStateAttribute would otherwise collide.
// SessionStorage is the method: the storage key is the type FullName and has no principal,
// so a new tab does not see the text. The parameterless JsonConstructor is the one the
// serializer calls; the store uses the sender constructor. A parameterized serializer
// constructor is also a DI candidate, and the container rejects the pair as ambiguous.
// Secrets are not properties. A form key that names an API-key action is rejected
// by the save handler. The post-processor writes this object after each of its actions, so
// callers pause before they dispatch.
// IsSecretForm: True when form names an API-key field. Those are never stored.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

using PersistentStateAttribute = TimeWarp.Features.Persistence.PersistentStateAttribute;
using PersistentStateMethod = TimeWarp.Features.Persistence.PersistentStateMethod;

public sealed record FormDraftEntry(string DraftJson, string BaselineJson);

[StateAccess]
[PersistentState(PersistentStateMethod.SessionStorage)]
public sealed partial class FormDraftState : State<FormDraftState>
{
  [JsonInclude]
  public Dictionary<string, FormDraftEntry> Drafts { get; private set; } = new(StringComparer.Ordinal);

  [JsonInclude]
  public string PrincipalId { get; private set; } = "";

  public FormDraftState(ISender<ClientPipeline> sender)
    : base(sender)
  {
  }

  [JsonConstructor]
  public FormDraftState()
  {
  }

  public static string StorageKey(string form, string? organizationId) =>
    organizationId is null ? form : $"{organizationId}:{form}";

  public static bool IsSecretForm(string form)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(form);
    return form.Contains("ChatTarget", StringComparison.Ordinal);
  }

  public override void Initialize()
  {
    Drafts = new Dictionary<string, FormDraftEntry>(StringComparer.Ordinal);
    PrincipalId = "";
  }

  private void Put(string form, FormDraftEntry formDraftEntry) =>
    Drafts = new Dictionary<string, FormDraftEntry>(Drafts, StringComparer.Ordinal) { [form] = formDraftEntry };

  private void Remove(string form)
  {
    if (!Drafts.ContainsKey(form))
    {
      return;
    }

    Dictionary<string, FormDraftEntry> next = new(Drafts, StringComparer.Ordinal);
    next.Remove(form);
    Drafts = next;
  }

  private void Adopt(string principalId)
  {
    Drafts = new Dictionary<string, FormDraftEntry>(StringComparer.Ordinal);
    PrincipalId = principalId;
  }
}
