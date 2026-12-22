#region Purpose
// Source-generated JSON for the site-settings accepted Entra tenant list.
#endregion

#region Design
// JsonSerializerDefaults.Web keeps camelCase names, case-insensitive reads, and null domains.
// The reflection overloads are IL2026 and IL3050.
#endregion

namespace TimeWarp.Identity;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(List<EntraAcceptedTenant>))]
internal sealed partial class EntraTenantJsonContext : JsonSerializerContext;
