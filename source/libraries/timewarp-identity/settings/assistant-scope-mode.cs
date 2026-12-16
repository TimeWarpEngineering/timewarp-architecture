#region Purpose
// Site-settings switch for whether Ask on the host or site key is kept to this application.
#endregion

#region Design
// InstructionsOnly is the zero value, so a migrated row or a JSON body that omits the field
// stays scoped: the site key is the one that pays. Off sends the client instructions unchanged.
// There is no member for the person's own key. That bypass is ChatTargetOrigin.User on the
// relay and follows the key that turn used, not a setting. Undefined values are rejected, the
// same way AiByokMode is. The OpenAPI schema description is the Description attribute.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("Whether Ask on the host or site key answers only about this app.")]
public enum AssistantScopeMode
{
  InstructionsOnly = 0,

  Off = 1
}
