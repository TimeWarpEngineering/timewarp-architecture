#region Purpose
// Well-known public HTTPS OpenAI-compatible chat-target endpoints, plus Other for a custom URL.
#endregion

#region Design
// The UI maps a stored normalized Endpoint back to a preset id; an unknown URL is Other. The
// catalog never includes localhost or Ollama. Persistence is the URL, not the id. MatchId
// compares NormalizeEndpoint with ordinal ignore-case so a trailing slash still hits the preset.
// OtherId: The custom-endpoint choice. Its Endpoint is null; the form owns the URL.
// Each preset's ChatTargetRequestShape is a required constructor argument, so this table is the
// only per-provider list the probe and chat completions read (ShapeFor). Checked 2026-12-14:
// Anthropic /v1/models answers 400 without anthropic-version and pages at 20 by default (limit up
// to 1000, has_more, last_id, after_id); its /v1/chat/completions accepted Bearer alone, and the
// header is sent there too so the probe and chat agree. OpenRouter /models is public (200 with no
// key); /key answers 401 for a bad key. Gemini's OpenAI-compatible /models lists models/<id>; its
// chat completions documents the bare id, so the prefix is removed. xAI, OpenAI, Groq, Mistral,
// and DeepSeek take the plain shape.
// AnthropicVersion: The anthropic-version header value the probe and chat completions send.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class ChatTargetProviders
{
  public const string OtherId = "other";

  public sealed class Preset
  {
    public Preset(string id, string label, string? endpoint, ChatTargetRequestShape chatTargetRequestShape)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(id);
      ArgumentException.ThrowIfNullOrWhiteSpace(label);
      ArgumentNullException.ThrowIfNull(chatTargetRequestShape);
      Id = id;
      Label = label;
      Endpoint = endpoint;
      ChatTargetRequestShape = chatTargetRequestShape;
    }

    public string Id { get; }

    public string Label { get; }

    public string? Endpoint { get; }

    public ChatTargetRequestShape ChatTargetRequestShape { get; }

    public bool IsOther => Endpoint is null;
  }

  public const string AnthropicVersion = "2023-06-01";

  public static IReadOnlyList<Preset> All { get; } =
  [
    new("xai", "xAI", "https://api.x.ai/v1", ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape),
    new("openai", "OpenAI", "https://api.openai.com/v1", ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape),
    new("openrouter", "OpenRouter", "https://openrouter.ai/api/v1", new(validatePath: "/key")),
    new(
      "gemini",
      "Google Gemini",
      "https://generativelanguage.googleapis.com/v1beta/openai",
      new(modelIdPrefix: "models/")),
    new(
      "anthropic",
      "Anthropic",
      "https://api.anthropic.com/v1",
      new(
        headers: [new("anthropic-version", AnthropicVersion)],
        listQuery: "limit=1000",
        pageAfterParameter: "after_id")),
    new("groq", "Groq", "https://api.groq.com/openai/v1", ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape),
    new("mistral", "Mistral", "https://api.mistral.ai/v1", ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape),
    new("deepseek", "DeepSeek", "https://api.deepseek.com/v1", ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape),
    new(OtherId, "Other", null, ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape)
  ];

  public static ChatTargetRequestShape ShapeFor(string? endpoint) =>
    Find(MatchId(endpoint))?.ChatTargetRequestShape ?? ChatTargetRequestShape.OpenAiCompatibleChatTargetRequestShape;

  public static string MatchId(string? endpoint)
  {
    if (string.IsNullOrWhiteSpace(endpoint) || !ChatTargetFields.IsAcceptableEndpoint(endpoint))
    {
      return OtherId;
    }

    string normalized = ChatTargetFields.NormalizeEndpoint(endpoint);
    foreach (Preset preset in All)
    {
      if (preset.Endpoint is not null
        && string.Equals(
          normalized,
          ChatTargetFields.NormalizeEndpoint(preset.Endpoint),
          StringComparison.OrdinalIgnoreCase))
      {
        return preset.Id;
      }
    }

    return OtherId;
  }

  public static Preset? Find(string? id)
  {
    if (string.IsNullOrWhiteSpace(id))
    {
      return null;
    }

    foreach (Preset preset in All)
    {
      if (string.Equals(preset.Id, id, StringComparison.Ordinal))
      {
        return preset;
      }
    }

    return null;
  }
}
