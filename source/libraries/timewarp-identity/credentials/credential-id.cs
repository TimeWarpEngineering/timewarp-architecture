#region Purpose
// Stable credential identity: a non-empty Guid that never recycles and distinguishes one credential from another.
#endregion

#region Design
// Mirrors PrincipalId via [TypedId] so call sites cannot mix principal Guids with credential Guids (RFC D3). Empty is
// rejected by From/JsonConverter — an unassigned id is not a credential. New uses Guid v7 for time-sortable ids.
// CredentialId: TypedId attribute namespace: dual-mode MSBuild <Using> in timewarp-identity.csproj.
// CredentialId: Stable typed identity for a credential — distinct from so Guids cannot be mixed.
#endregion

namespace TimeWarp.Identity;

[TypedId]
public readonly partial record struct CredentialId;

