#region Purpose
// Stable typed identity for a delegation: the host record that lets an agent act for a human.
#endregion

#region Design
// Task 409. A [TypedId] like CredentialId so a delegation Guid cannot be mixed with a principal or
// credential Guid. The host mints it: on web-server it carries the agent-human link id's Guid.
// This library only stores it on a delegated token and hands it back on Validate.
#endregion

namespace TimeWarp.Identity;

[System.ComponentModel.Description("Stable typed identity for a delegation that lets an agent act for a human.")]
[TypedId]
public readonly partial record struct DelegationId;
