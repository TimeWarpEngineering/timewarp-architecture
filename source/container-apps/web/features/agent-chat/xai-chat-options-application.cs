#region Purpose
// Bound XAI configuration. The API key is optional so a missing secret never fails startup.
#endregion

#region Design
// Empty Model and Endpoint fall back to XaiChatDefaults inside the upstream. UseFakeUpstream
// is honored only in Development and Testing, and only when set. It is not in appsettings.
// A developer who turns the flag on in Development replaces the real Grok client.
// RecordChats, PrivacyNotice, and PrivacyUrl are the per-app chat-recording notice (task 347).
// They default to XaiChatDefaults, so an app that sets nothing records nothing and shows nothing.
// StarterPrompts is the Ask empty-state list (task 348). It is get-only so configuration binding
// fills it; empty means AgentChatStarterPrompts.Defaults.
// EnableSensitiveTelemetry defaults to false. A deployed app does not export prompt or reply
// bodies. Development appsettings sets it true so local Aspire and SigNoz capture them.
// ApiKey: xAI API key from user-secrets or the environment. Never from appsettings.
// EnableSensitiveTelemetry: When true, GenAI spans include prompt and reply text. Defaults to
// false, so a deployed app does not export message bodies. The API key is never a span attribute.
// RecordChats: True when this deployment records chats. Ask shows the notice only when true.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public sealed class XaiChatOptions
{
  public const string SectionName = XaiChatDefaults.SectionName;

  public string? ApiKey { get; set; }

  public string Model { get; set; } = XaiChatDefaults.DefaultModel;

  public string Endpoint { get; set; } = XaiChatDefaults.DefaultEndpoint;

  public bool UseFakeUpstream { get; set; }

  public bool EnableSensitiveTelemetry { get; set; }

  public bool RecordChats { get; set; } = XaiChatDefaults.RecordChats;

  public string? PrivacyNotice { get; set; } = XaiChatDefaults.PrivacyNotice;

  [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1056:URI-like properties should not be strings",
    Justification = "PrivacyUrl is a relative app path or an absolute href, bound from configuration.")]
  public string? PrivacyUrl { get; set; } = XaiChatDefaults.PrivacyUrl;

  public IList<AgentChatStarterPrompt> StarterPrompts { get; } = [];
}
