#region Purpose
// One OpenAI-compatible chat target: endpoint, model, and API key, plus its protected JSON payload.
#endregion

#region Design
// A site or user target is one protected-secret row whose plaintext is
// {"endpoint":…,"model":…,"apiKey":…} (task 454). FromPayload returns null for anything that is not
// that object with three acceptable fields, so a row in another shape reads as NeedsReplacement
// and is never sent upstream. ToString names the endpoint and model only, so a target that reaches
// a log or an interpolated string does not print the key. The JSON is written and read by hand
// with Utf8JsonWriter and JsonDocument, so no serializer metadata is needed.
// ToPayload: The plaintext handed to IProtectedSecretStore. Contains the key; never log it.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public sealed class ChatTarget
{
  private const string EndpointProperty = "endpoint";
  private const string ModelProperty = "model";
  private const string ApiKeyProperty = "apiKey";

  public ChatTarget(string endpoint, string model, string apiKey)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
    ArgumentException.ThrowIfNullOrWhiteSpace(model);
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    Endpoint = ChatTargetFields.NormalizeEndpoint(endpoint);
    Model = model.Trim();
    ApiKey = apiKey.Trim();
  }

  public string Endpoint { get; }

  public string Model { get; }

  public string ApiKey { get; }

  public string Suffix => ProtectedSecretSuffix.From(ApiKey);

  public override string ToString() => Endpoint + " " + Model;

  public string ToPayload()
  {
    using MemoryStream memoryStream = new();
    using (Utf8JsonWriter utf8JsonWriter = new(memoryStream))
    {
      utf8JsonWriter.WriteStartObject();
      utf8JsonWriter.WriteString(EndpointProperty, Endpoint);
      utf8JsonWriter.WriteString(ModelProperty, Model);
      utf8JsonWriter.WriteString(ApiKeyProperty, ApiKey);
      utf8JsonWriter.WriteEndObject();
    }

    return Encoding.UTF8.GetString(memoryStream.ToArray());
  }

  public static ChatTarget? FromPayload(string? payload)
  {
    if (string.IsNullOrWhiteSpace(payload))
    {
      return null;
    }

    try
    {
      using var jsonDocument = JsonDocument.Parse(payload);
      JsonElement rootJsonElement = jsonDocument.RootElement;
      if (rootJsonElement.ValueKind != JsonValueKind.Object)
      {
        return null;
      }

      string? endpoint = ReadString(rootJsonElement, EndpointProperty);
      string? model = ReadString(rootJsonElement, ModelProperty);
      string? apiKey = ReadString(rootJsonElement, ApiKeyProperty);
      return ChatTargetFields.IsAcceptable(endpoint, model, apiKey)
        ? new ChatTarget(endpoint!, model!, apiKey!)
        : null;
    }
    catch (JsonException)
    {
      return null;
    }
  }

  private static string? ReadString(JsonElement jsonElement, string propertyName) =>
    jsonElement.TryGetProperty(propertyName, out JsonElement propertyJsonElement)
      && propertyJsonElement.ValueKind == JsonValueKind.String
      ? propertyJsonElement.GetString()
      : null;
}
