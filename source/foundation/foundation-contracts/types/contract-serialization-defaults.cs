#region Purpose
// Single authority for the JSON serializer options used across the contract seam.
#endregion

#region Design
// The contract seam (SPA client, mock services, test harnesses, contract round-trip tests, and
// the server host via Apply on MVC JsonOptions + HttpJsonOptions) must serialize identically or
// drift silently: camelCase JSON property names matching ASP.NET Core's Web defaults.
//
// Enums on the wire are PascalCase member-name strings (JsonStringEnumConverter with namingPolicy
// null so member names write as declared; allowIntegerValues: false so integers and unknown
// strings fail closed with JsonException rather than mapping to 0/None). Read is case-insensitive
// (STJ default) — not a silent None map. Pure discriminators with no per-member behavior stay
// PLAIN C# enums: contract discriminators are plain C# enums. foundation-domain Enumeration is
// kept out of contracts so contracts carry no domain dependency (EnumerationJsonConverterFactory
// exists in foundation-domain but is NOT registered here; an app that needs it adds it to its own
// JsonSerializerOptions).
// Trigger: the first contract that genuinely needs an Enumeration - per-member behavior a plain
// enum cannot carry - triggers extracting Enumeration + its converter into a small standalone
// package that both contracts and domain reference, then registering the converter here (see
// the extraction analysis).
//
// Declaring options once here removes copies that previously agreed only by convention. Options is
// a shared instance (System.Text.Json freezes options on first use; no seam participant mutates
// them); Apply targets DI's Configure pattern. Rejected alternative: keep integers + a TWA
// renumber-guard analyzer — more ceremony, less self-describing for agent consumers.
#endregion

namespace TimeWarp.Foundation.Types;

public static class ContractSerializationDefaults
{
  public static JsonSerializerOptions JsonSerializerOptions { get; } = CreateOptions();

  public static void Apply(JsonSerializerOptions jsonSerializerOptions)
  {
    jsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    if (!jsonSerializerOptions.Converters.OfType<JsonStringEnumConverter>().Any())
    {
      jsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
    }
  }

  private static JsonSerializerOptions CreateOptions()
  {
    JsonSerializerOptions jsonSerializerOptions = new();
    Apply(jsonSerializerOptions);
    return jsonSerializerOptions;
  }
}
