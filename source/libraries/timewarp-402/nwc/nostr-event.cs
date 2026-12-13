#region Purpose
// A signed Nostr event (NIP-01): id from the canonical serialization, BIP-340 signature, and the JSON a relay carries.
#endregion

#region Design
// The id is lowercase hex SHA-256 of the UTF-8 array [0, pubkey, created_at, kind, tags,
// content] with no whitespace, strings escaped exactly as NIP-01 lists (\n, \", \\, \r, \t, \b,
// \f; every other character verbatim), so the id matches what relays and wallets compute.
// Create signs with a secret key; IsValid recomputes the id and checks the signature against
// pubkey, which NwcClient requires of every response before it decrypts. TryRead never throws on
// relay JSON: any missing or mistyped member returns null.
#endregion

namespace TimeWarp.X402;

public sealed record NostrEvent
{
  public required string Id { get; init; }

  public required string PubKey { get; init; }

  public required long CreatedAt { get; init; }

  public required int Kind { get; init; }

  public required IReadOnlyList<IReadOnlyList<string>> Tags { get; init; }

  public required string Content { get; init; }

  public required string Sig { get; init; }

  public static NostrEvent Create(
    ReadOnlySpan<byte> secretKey,
    long createdAt,
    int kind,
    IReadOnlyList<IReadOnlyList<string>> tags,
    string content,
    ReadOnlySpan<byte> auxiliaryRandom32 = default)
  {
    ArgumentNullException.ThrowIfNull(tags);
    ArgumentNullException.ThrowIfNull(content);
    string pubKey = NostrKeys.GetPublicKeyHex(secretKey);
    string id = ComputeId(pubKey, createdAt, kind, tags, content);
    byte[] signature = NostrKeys.Sign(secretKey, Convert.FromHexString(id), auxiliaryRandom32);
    return new NostrEvent
    {
      Id = id,
      PubKey = pubKey,
      CreatedAt = createdAt,
      Kind = kind,
      Tags = tags,
      Content = content,
      Sig = Convert.ToHexStringLower(signature),
    };
  }

  public static string ComputeId(string pubKey, long createdAt, int kind, IReadOnlyList<IReadOnlyList<string>> tags, string content)
  {
    ArgumentNullException.ThrowIfNull(pubKey);
    ArgumentNullException.ThrowIfNull(tags);
    ArgumentNullException.ThrowIfNull(content);
    StringBuilder stringBuilder = new("[0,");
    AppendString(stringBuilder, pubKey);
    stringBuilder.Append(',').Append(createdAt.ToString(CultureInfo.InvariantCulture));
    stringBuilder.Append(',').Append(kind.ToString(CultureInfo.InvariantCulture)).Append(",[");
    for (int tagIndex = 0; tagIndex < tags.Count; tagIndex++)
    {
      if (tagIndex > 0)
      {
        stringBuilder.Append(',');
      }

      stringBuilder.Append('[');
      for (int valueIndex = 0; valueIndex < tags[tagIndex].Count; valueIndex++)
      {
        if (valueIndex > 0)
        {
          stringBuilder.Append(',');
        }

        AppendString(stringBuilder, tags[tagIndex][valueIndex]);
      }

      stringBuilder.Append(']');
    }

    stringBuilder.Append("],");
    AppendString(stringBuilder, content);
    stringBuilder.Append(']');
    return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
  }

  public bool IsValid()
  {
    if (!IsHex(Id, 64) || !IsHex(PubKey, 64) || !IsHex(Sig, 128))
    {
      return false;
    }

    string id = ComputeId(PubKey, CreatedAt, Kind, Tags, Content);
    return string.Equals(id, Id, StringComparison.Ordinal)
      && NostrKeys.Verify(Convert.FromHexString(PubKey), Convert.FromHexString(Id), Convert.FromHexString(Sig));
  }

  public string? FirstTagValue(string name)
  {
    foreach (IReadOnlyList<string> tag in Tags)
    {
      if (tag.Count >= 2 && string.Equals(tag[0], name, StringComparison.Ordinal))
      {
        return tag[1];
      }
    }

    return null;
  }

  public JsonObject ToJsonObject()
  {
    JsonArray tagsJsonArray = [];
    foreach (IReadOnlyList<string> tag in Tags)
    {
      JsonArray tagJsonArray = [];
      foreach (string value in tag)
      {
        tagJsonArray.Add(value);
      }

      tagsJsonArray.Add(tagJsonArray);
    }

    return new JsonObject
    {
      ["id"] = Id,
      ["pubkey"] = PubKey,
      ["created_at"] = CreatedAt,
      ["kind"] = Kind,
      ["tags"] = tagsJsonArray,
      ["content"] = Content,
      ["sig"] = Sig,
    };
  }

  public static NostrEvent? TryRead(JsonElement jsonElement)
  {
    if (jsonElement.ValueKind != JsonValueKind.Object
      || !TryGetString(jsonElement, "id", out string? id)
      || !TryGetString(jsonElement, "pubkey", out string? pubKey)
      || !TryGetString(jsonElement, "content", out string? content)
      || !TryGetString(jsonElement, "sig", out string? sig)
      || !jsonElement.TryGetProperty("created_at", out JsonElement createdAtJsonElement)
      || !createdAtJsonElement.TryGetInt64(out long createdAt)
      || !jsonElement.TryGetProperty("kind", out JsonElement kindJsonElement)
      || !kindJsonElement.TryGetInt32(out int kind)
      || !jsonElement.TryGetProperty("tags", out JsonElement tagsJsonElement)
      || tagsJsonElement.ValueKind != JsonValueKind.Array)
    {
      return null;
    }

    List<IReadOnlyList<string>> tags = [];
    foreach (JsonElement tagJsonElement in tagsJsonElement.EnumerateArray())
    {
      if (tagJsonElement.ValueKind != JsonValueKind.Array)
      {
        return null;
      }

      List<string> tag = [];
      foreach (JsonElement valueJsonElement in tagJsonElement.EnumerateArray())
      {
        if (valueJsonElement.ValueKind != JsonValueKind.String)
        {
          return null;
        }

        tag.Add(valueJsonElement.GetString()!);
      }

      tags.Add(tag);
    }

    return new NostrEvent
    {
      Id = id,
      PubKey = pubKey,
      CreatedAt = createdAt,
      Kind = kind,
      Tags = tags,
      Content = content,
      Sig = sig,
    };
  }

  private static bool TryGetString(JsonElement jsonElement, string name, [NotNullWhen(true)] out string? value)
  {
    value = jsonElement.TryGetProperty(name, out JsonElement valueJsonElement) && valueJsonElement.ValueKind == JsonValueKind.String
      ? valueJsonElement.GetString()
      : null;
    return value is not null;
  }

  private static bool IsHex(string value, int length)
  {
    if (value.Length != length)
    {
      return false;
    }

    foreach (char character in value)
    {
      if (character is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
      {
        return false;
      }
    }

    return true;
  }

  private static void AppendString(StringBuilder stringBuilder, string value)
  {
    stringBuilder.Append('"');
    foreach (char character in value)
    {
      switch (character)
      {
        case '\n':
          stringBuilder.Append("\\n");
          break;
        case '"':
          stringBuilder.Append("\\\"");
          break;
        case '\\':
          stringBuilder.Append("\\\\");
          break;
        case '\r':
          stringBuilder.Append("\\r");
          break;
        case '\t':
          stringBuilder.Append("\\t");
          break;
        case '\b':
          stringBuilder.Append("\\b");
          break;
        case '\f':
          stringBuilder.Append("\\f");
          break;
        default:
          stringBuilder.Append(character);
          break;
      }
    }

    stringBuilder.Append('"');
  }
}
