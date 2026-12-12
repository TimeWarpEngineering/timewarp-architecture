#region Purpose
// Well-known public HTTPS OpenAI-compatible chat-target endpoints, plus Other for a custom URL.
#endregion

#region Design
// The UI maps a stored normalized Endpoint back to a preset id; an unknown URL is Other. The
// catalog never includes localhost or Ollama. Persistence is the URL, not the id. MatchId
// compares NormalizeEndpoint with ordinal ignore-case so a trailing slash still hits the preset.
// OtherId: The custom-endpoint choice. Its Endpoint is null; the form owns the URL.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats;

public static class ChatTargetProviders
{
  public const string OtherId = "other";

  public sealed class Preset
  {
    public Preset(string id, string label, string? endpoint)
    {
      ArgumentException.ThrowIfNullOrWhiteSpace(id);
      ArgumentException.ThrowIfNullOrWhiteSpace(label);
      Id = id;
      Label = label;
      Endpoint = endpoint;
    }

    public string Id { get; }

    public string Label { get; }

    public string? Endpoint { get; }

    public bool IsOther => Endpoint is null;
  }

  public static IReadOnlyList<Preset> All { get; } =
  [
    new("xai", "xAI", "https://api.x.ai/v1"),
    new("openai", "OpenAI", "https://api.openai.com/v1"),
    new("openrouter", "OpenRouter", "https://openrouter.ai/api/v1"),
    new("gemini", "Google Gemini", "https://generativelanguage.googleapis.com/v1beta/openai"),
    new("anthropic", "Anthropic", "https://api.anthropic.com/v1"),
    new("groq", "Groq", "https://api.groq.com/openai/v1"),
    new("mistral", "Mistral", "https://api.mistral.ai/v1"),
    new("deepseek", "DeepSeek", "https://api.deepseek.com/v1"),
    new(OtherId, "Other", null)
  ];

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
