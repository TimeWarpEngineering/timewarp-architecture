#region Purpose
// What a method needs to verify one credential: the parsed credential, the bound request, the method options, and when the challenge was issued.
#endregion

namespace TimeWarp.X402;

public sealed record MppVerificationRequest(
  MppCredential MppCredential,
  JsonElement Request,
  MppMethodOptions MppMethodOptions,
  DateTimeOffset IssuedAt);
