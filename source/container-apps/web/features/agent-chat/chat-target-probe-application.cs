#region Purpose
// Checks a chat target's endpoint and API key with a cheap call before the target is stored.
#endregion

#region Design
// A failure does not save. The problem detail is safe to show: it never contains the key.
// The server implementation calls GET {endpoint}/models. Tests substitute this port.
// ValidateAsync: True when the provider accepted the key. A problem means do not store it.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public interface IChatTargetProbe
{
  Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(string endpoint, string apiKey, CancellationToken cancellationToken);
}
