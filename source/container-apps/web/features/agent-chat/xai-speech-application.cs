#region Purpose
// Builds the xAI streaming speech-to-text URI and reads its events. No network.
#endregion

#region Design
// wss://api.x.ai/v1/stt (docs.x.ai stt-streaming.ws.json, checked 2026-11-24). The root is
// AiChatDefaults.SpeechEndpoint, its own constant: speech does not read AI:Endpoint, so a chat
// target on another provider leaves dictation on xAI (task 454). Its scheme becomes wss (http
// becomes ws when a test passes a local root). Query:
// sample_rate, encoding=pcm (signed 16-bit little-endian), interim_results=true for the live
// preview, and the model. Auth is the Authorization: Bearer header the server sets.
// Upstream events: transcript.created (ready), transcript.partial with is_final and speech_final,
// transcript.done, error. Observed on 2026-11-24: an interim partial carries the text of the
// current chunk so far, a chunk final locks that chunk, an utterance final (speech_final) repeats
// the whole utterance, and transcript.done arrives after audio.done with empty text. So the
// transcript is built here (DictationTranscript), not read from transcript.done. Done text is used
// only when nothing else arrived. An error event's message is not kept, so it cannot reach a log
// or the browser.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class XaiSpeech
{
  public const string CreatedType = "transcript.created";

  public const string AudioDoneMessage = """{"type":"audio.done"}""";

  public static Uri StreamUri(int sampleRate) => StreamUri(AiChatDefaults.SpeechEndpoint, sampleRate);

  public static Uri StreamUri(string? endpoint, int sampleRate)
  {
    if (!TranscribeAgentAudio.IsSupportedSampleRate(sampleRate))
    {
      throw new ArgumentOutOfRangeException(nameof(sampleRate), sampleRate, "Sample rate is not supported.");
    }

    string root = string.IsNullOrWhiteSpace(endpoint)
      ? AiChatDefaults.SpeechEndpoint
      : endpoint.TrimEnd('/');
    string socketRoot;
    if (root.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
    {
      socketRoot = "ws://" + root["http://".Length..];
    }
    else if (root.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
    {
      socketRoot = "wss://" + root["https://".Length..];
    }
    else
    {
      socketRoot = root;
    }

    string query =
      "?sample_rate=" + sampleRate.ToString(System.Globalization.CultureInfo.InvariantCulture)
      + "&encoding=pcm&interim_results=true&model=" + Uri.EscapeDataString(AiChatDefaults.SpeechToTextModel);
    return new Uri(socketRoot + AiChatDefaults.SpeechToTextPath + query);
  }

  public static bool IsCreated(string json) => TypeOf(json) == CreatedType;

  public static SpeechEvent Parse(string json)
  {
    try
    {
      using var jsonDocument = JsonDocument.Parse(json);
      JsonElement root = jsonDocument.RootElement;
      if (root.ValueKind != JsonValueKind.Object)
      {
        return new SpeechEvent(SpeechEventKind.Error, string.Empty);
      }

      string? type = StringProperty(root, "type");
      string text = StringProperty(root, "text") ?? string.Empty;
      return type switch
      {
        "transcript.partial" when BoolProperty(root, "is_final") && BoolProperty(root, "speech_final") =>
          new SpeechEvent(SpeechEventKind.UtteranceFinal, text),
        "transcript.partial" when BoolProperty(root, "is_final") => new SpeechEvent(SpeechEventKind.ChunkFinal, text),
        "transcript.partial" => new SpeechEvent(SpeechEventKind.Interim, text),
        "transcript.done" => new SpeechEvent(SpeechEventKind.Done, text),
        "error" => new SpeechEvent(SpeechEventKind.Error, string.Empty),
        _ => new SpeechEvent(SpeechEventKind.Ignored, string.Empty)
      };
    }
    catch (JsonException)
    {
      return new SpeechEvent(SpeechEventKind.Error, string.Empty);
    }
  }

  private static string? TypeOf(string json)
  {
    try
    {
      using var jsonDocument = JsonDocument.Parse(json);
      return jsonDocument.RootElement.ValueKind == JsonValueKind.Object
        ? StringProperty(jsonDocument.RootElement, "type")
        : null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static string? StringProperty(JsonElement element, string name) =>
    element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
      ? value.GetString()
      : null;

  private static bool BoolProperty(JsonElement element, string name) =>
    element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;
}

public sealed class DictationTranscript
{
  private readonly List<string> Utterances = [];
  private readonly List<string> Chunks = [];
  private string Interim = string.Empty;
  private string DoneText = string.Empty;

  public bool Apply(SpeechEvent speechEvent)
  {
    string before = Text;
    switch (speechEvent.SpeechEventKind)
    {
      case SpeechEventKind.Interim:
        Interim = speechEvent.Text;
        break;
      case SpeechEventKind.ChunkFinal:
        Chunks.Add(speechEvent.Text);
        Interim = string.Empty;
        break;
      case SpeechEventKind.UtteranceFinal:
        Utterances.Add(speechEvent.Text);
        Chunks.Clear();
        Interim = string.Empty;
        break;
      case SpeechEventKind.Done:
        Interim = string.Empty;
        DoneText = speechEvent.Text;
        break;
      default:
        return false;
    }

    return !string.Equals(before, Text, StringComparison.Ordinal);
  }

  public string Text
  {
    get
    {
      StringBuilder stringBuilder = new();
      foreach (string part in Utterances)
      {
        Append(stringBuilder, part);
      }

      foreach (string part in Chunks)
      {
        Append(stringBuilder, part);
      }

      Append(stringBuilder, Interim);
      if (stringBuilder.Length == 0)
      {
        Append(stringBuilder, DoneText);
      }

      return stringBuilder.ToString();
    }
  }

  private static void Append(StringBuilder stringBuilder, string part)
  {
    string trimmed = part.Trim();
    if (trimmed.Length == 0)
    {
      return;
    }

    if (stringBuilder.Length > 0)
    {
      stringBuilder.Append(' ');
    }

    stringBuilder.Append(trimmed);
  }
}
