#region Purpose
// The outcome of a completed agent key registration: the new agent principal and its key id.
#endregion

#region Design
// Strings, not PrincipalId: this is the wire result an agent stores or prints, and it keeps the
// client free of the server's typed-id JSON converters. KeyId is base64url and equals
// AgentKeyPair.KeyId for the key that registered.
#endregion

namespace TimeWarp.Identity;

public sealed record AgentKeyRegistration(string PrincipalId, string KeyId);
