#region Purpose
// Sentences Ask shows when no xAI key resolves or xAI refuses a turn, chosen by key origin and BYOK mode.
#endregion

#region Design
// Required names the user's Profile key only, because a site key would not be used. Allow names
// both, because either key works. Off tells the reader to ask an admin and keeps the host setup
// text, because that mode is the pre-BYOK path. None of the sentences include a key or the
// "Admin → AI" label; that label stays on AdminHint and is omitted when the mode is Required.
// Upstream failures (task 581): User is the person's own key, so the copy says "your" and points
// at Profile. Every other origin is the site's key: the copy says "the site's", asks for a site
// administrator, and adds the Profile hint only under Allow, where a personal key would be used.
// It never says "your team", because xAI's "team" is the site owner's account.
// AiByokCopy: Ask copy for a missing key or an upstream refusal. The key is not a parameter.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class AiByokCopy
{
  public const string SetYourKey = "Set your xAI API key on Profile.";

  public const string SetYourKeyOrAskAdmin =
    "Set your xAI API key on Profile, or ask an admin to set the site key.";

  public const string AskAdmin = "Ask an admin to set the site xAI API key.";

  public const string OwnKeyHint = "You can also set your own xAI API key on Profile.";

  public static string CreditsExhaustedDetail(ChatTargetOrigin chatTargetOrigin, AiByokMode aiByokMode) =>
    chatTargetOrigin == ChatTargetOrigin.User
      ? "Your xAI account has used its available credits or reached its monthly spending limit. "
        + "Add credits or raise the spending limit in the xAI console, or update your xAI API key on Profile."
      : WithOwnKeyHint
        (
          "The site's AI service has run out of credits or reached its spending limit. Contact a site administrator.",
          aiByokMode
        );

  public static string KeyRejectedDetail(ChatTargetOrigin chatTargetOrigin, AiByokMode aiByokMode) =>
    chatTargetOrigin == ChatTargetOrigin.User
      ? "xAI rejected your xAI API key. Check or update it on Profile."
      : WithOwnKeyHint("xAI rejected the site's xAI API key. Ask a site administrator to check it.", aiByokMode);

  public static string RateLimitedDetail(ChatTargetOrigin chatTargetOrigin) =>
    chatTargetOrigin == ChatTargetOrigin.User
      ? "Your xAI API key is rate-limited right now. Wait a moment and try again."
      : "The site's AI service is rate-limited right now. Wait a moment and try again.";

  public static string MissingKeyDetail(AiByokMode aiByokMode, bool development) =>
    aiByokMode switch
    {
      AiByokMode.Required => SetYourKey,
      AiByokMode.Allow => SetYourKeyOrAskAdmin,
      _ => AskAdmin + " " + AiChatDefaults.HostSetupText(development)
    };

  private static string WithOwnKeyHint(string sentence, AiByokMode aiByokMode) =>
    aiByokMode == AiByokMode.Allow ? sentence + " " + OwnKeyHint : sentence;
}
