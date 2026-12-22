#region Purpose
// Generated metadata for fixed browser payloads. Only the discovery document is written as an object.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, WriteIndented = true)]
[JsonSerializable(typeof(WebMcpDiscoveryCatalog.WebMcpDiscoveryDocument))]
[JsonSerializable(typeof(AskTagCandidate))]
[JsonSerializable(typeof(Dictionary<string, JsonElement>), TypeInfoPropertyName = "Arguments")]
[JsonSerializable(typeof(Dictionary<string, object>), TypeInfoPropertyName = "RelayArguments")]
internal sealed partial class BrowserJsonContext : JsonSerializerContext;
