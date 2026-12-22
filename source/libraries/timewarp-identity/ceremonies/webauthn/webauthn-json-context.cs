#region Purpose
// Source-generated JSON for WebAuthn ceremony options, clientDataJSON, and the AAGUID name map.
#endregion

#region Design
// Anonymous options objects cannot be listed on a JsonSerializerContext, and the reflection
// JsonSerializer overloads are IL2026 and IL3050. CamelCase property names and no other Web
// default match JsonSerializer.Serialize of those objects. JsonPropertyName on the creation
// options keeps rp, user, and authenticatorSelection. ClientData keeps its JsonPropertyName
// values. Dictionary keys in the AAGUID map are not renamed.
#endregion

namespace TimeWarp.Identity;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(WebAuthnCreationOptions))]
[JsonSerializable(typeof(WebAuthnRequestOptions))]
[JsonSerializable(typeof(ClientData))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class WebAuthnJsonContext : JsonSerializerContext;
