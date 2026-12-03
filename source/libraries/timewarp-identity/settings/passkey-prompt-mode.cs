#region Purpose
// Site-settings policy for the post-Entra passkey prompt: dismissible Soft vs blocking Required.
#endregion

#region Design
// RFC 219 D8 / shipped Soft (banner, Later dismisses). Required blocks app use
// after an Entra-issued session until a passkey is registered. Template default is Soft. None is
// not a stored value — Create rejects undefined enum members. Configuration does not own this
// field; administrators set it on the Settings page.
// The OpenAPI schema description is the Description attribute.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("Post-Entra passkey prompt policy: dismissible soft banner versus blocking required registration.")]
public enum PasskeyPromptMode
{
  Soft = 0,

  Required = 1
}
