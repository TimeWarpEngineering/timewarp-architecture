#region Purpose
// One MPP Payment challenge: the WWW-Authenticate auth-params a server issues and a client echoes back.
#endregion

#region Design
// draft-httpauth-payment-01 section 5.1. Request and Opaque are already base64url (no padding)
// of JCS JSON, so they are token characters; every value is still written as a quoted-string so
// one writer covers description text. Description is display only and outside the id binding;
// it is reduced to printable ASCII (Kestrel refuses other header bytes) and capped in length.
// The credential echoes these members as a JSON object (section 5.2), so ToJsonObject and
// TryRead are the two directions of that echo. Header is set only when the challenge asks for
// the Payment-Authorization field; a client must not add it otherwise, and the HMAC binding
// includes the slot only when present.
#endregion

namespace TimeWarp.X402;

public sealed record MppChallenge
{
  private const int MaxDescriptionLength = 200;

  public required string Id { get; init; }

  public required string Realm { get; init; }

  public required string Method { get; init; }

  public required string Intent { get; init; }

  public required string Request { get; init; }

  public string? Expires { get; init; }

  public string? Description { get; init; }

  public string? Digest { get; init; }

  public string? Header { get; init; }

  public string? Opaque { get; init; }

  public string ToHeaderValue()
  {
    StringBuilder stringBuilder = new(MppHeaders.Scheme);
    stringBuilder.Append(' ');
    AppendParameter(stringBuilder, "id", Id, first: true);
    AppendParameter(stringBuilder, "realm", Realm);
    AppendParameter(stringBuilder, "method", Method);
    AppendParameter(stringBuilder, "intent", Intent);
    AppendParameter(stringBuilder, "request", Request);
    AppendOptionalParameter(stringBuilder, "expires", Expires);
    AppendOptionalParameter(stringBuilder, "digest", Digest);
    AppendOptionalParameter(stringBuilder, "header", Header);
    AppendOptionalParameter(stringBuilder, "opaque", Opaque);
    AppendOptionalParameter(stringBuilder, "description", HeaderSafe(Description));
    return stringBuilder.ToString();
  }

  public JsonObject ToJsonObject()
  {
    JsonObject jsonObject = new()
    {
      ["id"] = Id,
      ["realm"] = Realm,
      ["method"] = Method,
      ["intent"] = Intent,
      ["request"] = Request,
    };
    AddOptional(jsonObject, "expires", Expires);
    AddOptional(jsonObject, "description", Description);
    AddOptional(jsonObject, "digest", Digest);
    AddOptional(jsonObject, "header", Header);
    AddOptional(jsonObject, "opaque", Opaque);
    return jsonObject;
  }

  public static MppChallenge? TryRead(JsonElement jsonElement)
  {
    if (jsonElement.ValueKind != JsonValueKind.Object)
    {
      return null;
    }

    string? id = ReadString(jsonElement, "id");
    string? realm = ReadString(jsonElement, "realm");
    string? method = ReadString(jsonElement, "method");
    string? intent = ReadString(jsonElement, "intent");
    string? request = ReadString(jsonElement, "request");
    if (string.IsNullOrEmpty(id) || realm is null || string.IsNullOrEmpty(method) || string.IsNullOrEmpty(intent) || string.IsNullOrEmpty(request))
    {
      return null;
    }

    return new MppChallenge
    {
      Id = id,
      Realm = realm,
      Method = method,
      Intent = intent,
      Request = request,
      Expires = ReadString(jsonElement, "expires"),
      Description = ReadString(jsonElement, "description"),
      Digest = ReadString(jsonElement, "digest"),
      Header = ReadString(jsonElement, "header"),
      Opaque = ReadString(jsonElement, "opaque"),
    };
  }

  private static string? ReadString(JsonElement jsonElement, string name) =>
    jsonElement.TryGetProperty(name, out JsonElement valueJsonElement) && valueJsonElement.ValueKind == JsonValueKind.String
      ? valueJsonElement.GetString()
      : null;

  private static void AddOptional(JsonObject jsonObject, string name, string? value)
  {
    if (value is not null)
    {
      jsonObject[name] = value;
    }
  }

  private static void AppendOptionalParameter(StringBuilder stringBuilder, string name, string? value)
  {
    if (!string.IsNullOrEmpty(value))
    {
      AppendParameter(stringBuilder, name, value);
    }
  }

  private static void AppendParameter(StringBuilder stringBuilder, string name, string value, bool first = false)
  {
    if (!first)
    {
      stringBuilder.Append(", ");
    }

    stringBuilder.Append(name).Append("=\"");
    foreach (char character in value)
    {
      if (character is '"' or '\\')
      {
        stringBuilder.Append('\\');
      }

      stringBuilder.Append(character);
    }

    stringBuilder.Append('"');
  }

  private static string? HeaderSafe(string? description)
  {
    if (string.IsNullOrWhiteSpace(description))
    {
      return null;
    }

    StringBuilder stringBuilder = new();
    foreach (char character in description)
    {
      if (stringBuilder.Length >= MaxDescriptionLength)
      {
        break;
      }

      stringBuilder.Append(character is >= ' ' and <= '~' ? character : ' ');
    }

    return stringBuilder.ToString().Trim();
  }
}
