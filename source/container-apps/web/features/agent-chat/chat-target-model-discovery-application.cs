#region Purpose
// Picks the API key for a /models request: a pasted key, or the stored key only when the endpoint matches.
#endregion

#region Design
// A stored key is never sent to a different host. Whitespace pasted text is treated as omitted.
// The same sentence covers a missing stored target and an endpoint mismatch, so the response does
// not reveal whether another host already has a key. ResolveApiKey: Pasted key wins; otherwise the
// stored target's key when NormalizeEndpoint matches ignore-case.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class ChatTargetModelDiscovery
{
  public static OneOf<string, SharedProblemDetails> ResolveApiKey(
    string endpoint,
    string? pastedApiKey,
    ChatTarget? storedChatTarget)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    if (!string.IsNullOrWhiteSpace(pastedApiKey))
    {
      return pastedApiKey.Trim();
    }

    if (storedChatTarget is null)
    {
      return ChatTargetProblems.ApiKeyRequired();
    }

    string requested = ChatTargetFields.NormalizeEndpoint(endpoint);
    if (!string.Equals(requested, storedChatTarget.Endpoint, StringComparison.OrdinalIgnoreCase))
    {
      return ChatTargetProblems.ApiKeyRequired();
    }

    return storedChatTarget.ApiKey;
  }
}
