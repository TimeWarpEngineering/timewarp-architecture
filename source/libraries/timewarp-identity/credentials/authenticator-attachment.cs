#region Purpose
// Authenticator attachment captured once at passkey registration: platform (built into the device), cross-platform (roaming / phone / security key), or unknown.
#endregion

#region Design
// Mirrors WebAuthn's AuthenticatorAttachment enumeration ("platform" / "cross-platform") plus Unknown
// for agent keys, Entra accounts, and browsers that expose neither PublicKeyCredential
// .authenticatorAttachment nor response transports. Stored as an int column; Unknown = 0
// so an unmapped legacy row reads as Unknown, never as a guess.
// The OpenAPI schema description is the Description attribute.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("Where the registering authenticator lives relative to the client device.")]
public enum AuthenticatorAttachment
{
  Unknown = 0,

  Platform = 1,

  CrossPlatform = 2
}
