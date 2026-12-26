#region Purpose
// Decides whether one Ask turn is kept to this app and builds the instructions the relay sends for it.
#endregion

#region Design
// Task 620. A turn is scoped when it runs on the host key or the site chat target and the
// site's AssistantScopeMode is InstructionsOnly. A User-origin turn is never scoped: the person
// pays with their own key, so the relay adds nothing and refuses nothing for scope. None never
// reaches the provider. The decision reads the ResolvedChatTarget of that turn, so it follows
// the key that turn used and there is no setting that turns the bypass on.
// Instructions inserts the effective scope text right after the identity sentence
// (AssistantIdentitySentence.LengthAt), or prepends it when the client text does not start with
// that sentence, followed by one space. Empty client text sends the scope text alone. The
// client's own text has already passed CompleteAgentChat.MaxInstructionsLength; the scope text
// is added after that check and does not count toward it.
// RejectsTurn: a scoped turn may not carry a client system message, which could replace the
// scope text. The web SPA does not send that role.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

public static class AnswerScope
{
  public const string SystemRole = "system";

  public static bool Applies(ResolvedChatTarget resolvedChatTarget)
  {
    ArgumentNullException.ThrowIfNull(resolvedChatTarget);
    return resolvedChatTarget.ChatTargetOrigin is ChatTargetOrigin.Host or ChatTargetOrigin.Site
      && resolvedChatTarget.AssistantScopeMode == AssistantScopeMode.InstructionsOnly;
  }

  public static bool RejectsTurn(Command command)
  {
    ArgumentNullException.ThrowIfNull(command);
    return command.Messages.Any(static turn => string.Equals(turn.Role, SystemRole, StringComparison.OrdinalIgnoreCase));
  }

  public static string Instructions(string? clientInstructions, string scopeText)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(scopeText);
    string scope = scopeText.Trim();
    if (string.IsNullOrWhiteSpace(clientInstructions))
    {
      return scope;
    }

    int identityLength = AssistantIdentitySentence.LengthAt(clientInstructions);
    return clientInstructions[..identityLength] + scope + " " + clientInstructions[identityLength..];
  }

  public static string? InstructionsFor(ResolvedChatTarget resolvedChatTarget, string? clientInstructions)
  {
    ArgumentNullException.ThrowIfNull(resolvedChatTarget);
    return Applies(resolvedChatTarget)
      ? Instructions(clientInstructions, ScopeInstructionsRules.Effective(resolvedChatTarget.ScopeInstructions, Settings.AssistantScopeDefaults.Instructions))
      : clientInstructions;
  }
}
