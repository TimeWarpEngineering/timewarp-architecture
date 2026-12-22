#region Purpose
// RFC 8785 JSON Canonicalization Scheme (JCS): one byte-exact text for a JSON value.
#endregion

#region Design
// The MPP request and opaque auth-params are base64url of JCS text, and the challenge id HMAC is
// over that text, so issuer and verifier must produce the same bytes for the same value.
// Rules (RFC 8785 section 3.2): no whitespace; object members sorted by their names as UTF-16
// code units (string.CompareOrdinal compares char values, which are UTF-16 code units); strings
// escape only quotation mark, reverse solidus, and controls below U+0020 (\b \t \n \f \r short
// forms, else \u00xx lowercase); numbers use the ECMAScript Number-to-String form of the
// shortest round-trip double. NaN and infinities are not JSON and throw. Duplicate names cannot
// occur in a JsonObject or a parsed JsonElement walk that this type is given.
#endregion

namespace TimeWarp.X402;

public static class JsonCanonicalizer
{
  public static string Canonicalize(JsonNode? jsonNode)
  {
    StringBuilder stringBuilder = new();
    WriteNode(stringBuilder, jsonNode);
    return stringBuilder.ToString();
  }

  public static string Canonicalize(JsonElement jsonElement)
  {
    StringBuilder stringBuilder = new();
    WriteElement(stringBuilder, jsonElement);
    return stringBuilder.ToString();
  }

  private static void WriteNode(StringBuilder stringBuilder, JsonNode? jsonNode)
  {
    if (jsonNode is null)
    {
      stringBuilder.Append("null");
      return;
    }

    using var jsonDocument = JsonDocument.Parse(jsonNode.ToJsonString());
    WriteElement(stringBuilder, jsonDocument.RootElement);
  }

  private static void WriteElement(StringBuilder stringBuilder, JsonElement jsonElement)
  {
    switch (jsonElement.ValueKind)
    {
      case JsonValueKind.Object:
        WriteObject(stringBuilder, jsonElement);
        break;
      case JsonValueKind.Array:
        stringBuilder.Append('[');
        bool first = true;
        foreach (JsonElement itemJsonElement in jsonElement.EnumerateArray())
        {
          if (!first)
          {
            stringBuilder.Append(',');
          }

          first = false;
          WriteElement(stringBuilder, itemJsonElement);
        }

        stringBuilder.Append(']');
        break;
      case JsonValueKind.String:
        WriteString(stringBuilder, jsonElement.GetString()!);
        break;
      case JsonValueKind.Number:
        stringBuilder.Append(FormatNumber(jsonElement.GetDouble()));
        break;
      case JsonValueKind.True:
        stringBuilder.Append("true");
        break;
      case JsonValueKind.False:
        stringBuilder.Append("false");
        break;
      case JsonValueKind.Null:
        stringBuilder.Append("null");
        break;
      default:
        throw new InvalidOperationException($"Cannot canonicalize JSON value kind {jsonElement.ValueKind}.");
    }
  }

  private static void WriteObject(StringBuilder stringBuilder, JsonElement jsonElement)
  {
    List<JsonProperty> members = [.. jsonElement.EnumerateObject()];
    members.Sort(static (leftJsonProperty, rightJsonProperty) => string.CompareOrdinal(leftJsonProperty.Name, rightJsonProperty.Name));
    stringBuilder.Append('{');
    for (int index = 0; index < members.Count; index++)
    {
      if (index > 0)
      {
        stringBuilder.Append(',');
      }

      WriteString(stringBuilder, members[index].Name);
      stringBuilder.Append(':');
      WriteElement(stringBuilder, members[index].Value);
    }

    stringBuilder.Append('}');
  }

  private static void WriteString(StringBuilder stringBuilder, string value)
  {
    stringBuilder.Append('"');
    foreach (char character in value)
    {
      switch (character)
      {
        case '"':
          stringBuilder.Append("\\\"");
          break;
        case '\\':
          stringBuilder.Append("\\\\");
          break;
        case '\b':
          stringBuilder.Append("\\b");
          break;
        case '\t':
          stringBuilder.Append("\\t");
          break;
        case '\n':
          stringBuilder.Append("\\n");
          break;
        case '\f':
          stringBuilder.Append("\\f");
          break;
        case '\r':
          stringBuilder.Append("\\r");
          break;
        default:
          if (character < ' ')
          {
            stringBuilder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
          }
          else
          {
            stringBuilder.Append(character);
          }

          break;
      }
    }

    stringBuilder.Append('"');
  }

  internal static string FormatNumber(double value)
  {
    if (double.IsNaN(value) || double.IsInfinity(value))
    {
      throw new InvalidOperationException("NaN and infinity are not valid JSON numbers.");
    }

    if (value == 0)
    {
      return "0";
    }

    string sign = value < 0 ? "-" : "";
    string shortest = Math.Abs(value).ToString("R", CultureInfo.InvariantCulture);
    (string digits, int exponent) = SplitShortest(shortest);
    int digitCount = digits.Length;
    int pointPosition = exponent;

    if (digitCount <= pointPosition && pointPosition <= 21)
    {
      return sign + digits + new string('0', pointPosition - digitCount);
    }

    if (0 < pointPosition && pointPosition <= 21)
    {
      return sign + digits[..pointPosition] + "." + digits[pointPosition..];
    }

    if (-6 < pointPosition && pointPosition <= 0)
    {
      return sign + "0." + new string('0', -pointPosition) + digits;
    }

    int scientificExponent = pointPosition - 1;
    string mantissa = digitCount == 1 ? digits : digits[..1] + "." + digits[1..];
    return sign + mantissa + "e" + (scientificExponent >= 0 ? "+" : "-")
      + Math.Abs(scientificExponent).ToString(CultureInfo.InvariantCulture);
  }

  private static (string Digits, int PointPosition) SplitShortest(string shortest)
  {
    int exponentIndex = shortest.IndexOfAny(['E', 'e']);
    string mantissa = exponentIndex < 0 ? shortest : shortest[..exponentIndex];
    int exponent = exponentIndex < 0 ? 0 : int.Parse(shortest[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    int dotIndex = mantissa.IndexOf('.', StringComparison.Ordinal);
    string integerPart = dotIndex < 0 ? mantissa : mantissa[..dotIndex];
    string fractionPart = dotIndex < 0 ? "" : mantissa[(dotIndex + 1)..];
    string allDigits = integerPart + fractionPart;
    int pointPosition = integerPart.Length + exponent;
    int leadingZeros = 0;
    while (leadingZeros < allDigits.Length - 1 && allDigits[leadingZeros] == '0')
    {
      leadingZeros++;
    }

    allDigits = allDigits[leadingZeros..];
    pointPosition -= leadingZeros;
    allDigits = allDigits.TrimEnd('0');
    if (allDigits.Length == 0)
    {
      allDigits = "0";
    }

    return (allDigits, pointPosition);
  }
}
