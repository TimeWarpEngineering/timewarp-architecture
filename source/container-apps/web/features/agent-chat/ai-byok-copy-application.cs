#region Purpose
// Sentences Ask shows when no chat target resolves or the provider refuses a turn, chosen by key origin and BYOK mode.
#endregion

#region Design
// Required names the user's Profile key only, because a site key would not be used. Allow names
// both, because either key works. Off tells the reader to ask an admin and keeps the host setup
// text, because that mode is the pre-BYOK path. None of the sentences include a key or the
// "Admin → AI" label; that label stays on AdminHint and is omitted when the mode is Required.
// Upstream failures (task 581): User is the person's own key, so the copy says "your" and points
// at Profile. Every other origin is the site's key: the copy says "the site's", asks for a site
// administrator, and adds the Profile hint only under Allow, where a personal key would be used.
// It never says "your team" (a provider's "team" is the site owner's account) and never names a
// provider, because the target may be any OpenAI-compatible API (task 454).
// MemberMissingKeyDetail (task 635) is the missing-key sentence for a person without
// settings.write: the same Profile and ask-an-admin sentences, and for Off only the ask-an-admin
// sentence, never the host setup text, which names configuration keys and the user-secrets id.
// AiByokCopy: Ask copy for a missing key or an upstream refusal. The key is not a parameter.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class AiByokCopy
{
  public const string ReplaceYourKey = "Your saved chat key cannot be read. Replace it on Profile.";

  public const string SetYourKey = "Set your chat target on Profile.";

  public const string SetYourKeyOrAskAdmin =
    "Set your chat target on Profile, or ask an admin to set the site chat target.";

  public const string AskAdmin = "Ask an admin to set the site chat target.";

  public const string OwnKeyHint = "You can also set your own chat target on Profile.";

  public static string CreditsExhaustedDetail(ChatTargetOrigin chatTargetOrigin, AiByokMode aiByokMode) =>
    chatTargetOrigin == ChatTargetOrigin.User
      ? "Your provider account has used its available credits or reached its spending limit. "
        + "Add credits or raise the spending limit with the provider, or update the chat target on Profile."
      : WithOwnKeyHint
        (
          "The site's AI service has run out of credits or reached its spending limit. Contact a site administrator.",
          aiByokMode
        );

  public static string KeyRejectedDetail(ChatTargetOrigin chatTargetOrigin, AiByokMode aiByokMode) =>
    chatTargetOrigin == ChatTargetOrigin.User
      ? "The provider rejected the API key on your chat target. Check or update it on Profile."
      : WithOwnKeyHint("The provider rejected the site chat target's API key. Ask a site administrator to check it.", aiByokMode);

  public static string RateLimitedDetail(ChatTargetOrigin chatTargetOrigin) =>
    chatTargetOrigin == ChatTargetOrigin.User
      ? "The provider is rate-limiting the API key you set. Wait a moment and try again."
      : "The site's AI service is rate-limited right now. Wait a moment and try again.";

  public static string MissingKeyDetail(AiByokMode aiByokMode, bool development) =>
    aiByokMode switch
    {
      AiByokMode.Required => SetYourKey,
      AiByokMode.Allow => SetYourKeyOrAskAdmin,
      _ => AskAdmin + " " + AiChatDefaults.HostSetupText(development)
    };

  public static string MemberMissingKeyDetail(AiByokMode aiByokMode) =>
    aiByokMode switch
    {
      AiByokMode.Required => SetYourKey,
      AiByokMode.Allow => SetYourKeyOrAskAdmin,
      _ => AskAdmin
    };

  private static string WithOwnKeyHint(string sentence, AiByokMode aiByokMode) =>
    aiByokMode == AiByokMode.Allow ? sentence + " " + OwnKeyHint : sentence;
}
