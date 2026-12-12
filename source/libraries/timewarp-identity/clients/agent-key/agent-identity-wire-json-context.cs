#region Purpose
// Source-generated System.Text.Json metadata for the agent-key ceremony wire DTOs.
#endregion

#region Design
// AgentIdentityClient serializes its wire DTOs through this context so the ceremony works in a
// host that disables reflection-based serialization (the agent-identity CLI runfile does, and
// AOT hosts do). Web defaults (camelCase, case-insensitive read) and WhenWritingNull match the
// options the client used before.
#endregion

namespace TimeWarp.Identity;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AgentChallengeWire))]
[JsonSerializable(typeof(AgentRegisterRequestWire))]
[JsonSerializable(typeof(AgentRegisterResponseWire))]
[JsonSerializable(typeof(AgentTokenRequestWire))]
[JsonSerializable(typeof(AgentTokenResponseWire))]
internal sealed partial class AgentIdentityWireJsonContext : JsonSerializerContext;
