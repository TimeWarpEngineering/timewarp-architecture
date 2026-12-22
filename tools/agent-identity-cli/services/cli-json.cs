#region Purpose
// CamelCase System.Text.Json helpers for CLI wire DTOs.
#endregion
#region Design
// Matches the contract seam (ContractSerializationDefaults): camelCase property names and
// PascalCase string enums (allowIntegerValues: false) so this client speaks the same JSON
// shape as web-contracts without referencing that assembly. Serialization goes through
// CliJsonContext, which the source generator fills, because this runfile publishes with
// Native AOT. Callers pass the context's JsonTypeInfo so an unregistered type cannot
// fall back to reflection.
#endregion

namespace AgentIdentityCli.Services;

internal static class CliJson
{
  public static string Serialize<T>(T value, JsonTypeInfo<T> jsonTypeInfo)
  {
    ArgumentNullException.ThrowIfNull(jsonTypeInfo);
    return JsonSerializer.Serialize(value, jsonTypeInfo);
  }

  public static T? Deserialize<T>(string json, JsonTypeInfo<T> jsonTypeInfo)
  {
    ArgumentNullException.ThrowIfNull(jsonTypeInfo);
    return JsonSerializer.Deserialize(json, jsonTypeInfo);
  }
}
