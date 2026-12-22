#region Purpose
// Source-generated System.Text.Json metadata for the agent CLI's own JSON types.
#endregion

#region Design
// The file-based CLI defaults to PublishAot, so reflection serialization is a trim and
// AOT warning. CamelCase names, case-insensitive reads, and WhenWritingNull match the
// options CliJson used before. Enum conversion stays on the properties, not this
// attribute, so integers stay rejected.
#endregion

namespace AgentIdentityCli.Services;

[JsonSourceGenerationOptions
(
  PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
  PropertyNameCaseInsensitive = true,
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
)]
[JsonSerializable(typeof(WhoAmIResponse))]
[JsonSerializable(typeof(MeteredCapabilityWireResponse))]
[JsonSerializable(typeof(AgentStoreRecord))]
[JsonSerializable(typeof(KeyIdJson))]
[JsonSerializable(typeof(RegistrationJson))]
[JsonSerializable(typeof(TokenJson))]
internal sealed partial class CliJsonContext : JsonSerializerContext;
