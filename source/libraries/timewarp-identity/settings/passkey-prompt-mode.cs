#region Purpose
// Site-settings policy for the post-Entra passkey prompt: dismissible Soft vs blocking Required.
#endregion

#region Design
// RFC 219 D8 / shipped Soft (banner, Later dismisses). Required blocks app use
// after an Entra-issued session until a passkey is registered. Template default is Soft. None is
// not a stored value — Create rejects undefined enum members. Configuration does not own this
// field; administrators set it on the Settings page.
#endregion

namespace TimeWarp.Identity;

public enum PasskeyPromptMode
{
  Soft = 0,

  Required = 1
}
