#region Purpose
// Keep sorted draft arrays compact so stored baselines compare byte for byte.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[JsonSerializable(typeof(string[]))]
internal sealed partial class DraftJsonContext : JsonSerializerContext;
