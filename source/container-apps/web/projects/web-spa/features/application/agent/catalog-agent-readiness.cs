#region Purpose
// States of the Ask surface: probing, configured, no key, signed out, the probe failed, or turned off.
#endregion

#region Design
// Task 293: NotConfigured means only "the server answered and has no key". A 401 is
// Unauthenticated and any other failure is Error, so Ask never tells a signed-out user, or one whose
// request failed, to set a key that is already set. Off (task 635) is the AssistantOff refusal:
// an administrator turned the assistant off, and the surface does not render.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public enum CatalogAgentReadiness
{
  Unknown = 0,

  Configured = 1,

  NotConfigured = 2,

  Unauthenticated = 3,

  Error = 4,

  Off = 5
}
