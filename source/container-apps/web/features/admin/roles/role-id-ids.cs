#region Purpose
// Stable Role identity: a non-empty Guid that never recycles and identifies a product or custom role.
#endregion

#region Design
// [TypedId] generates the house BCL surface (Value/New/From, STJ converter, parsing, comparison),
// as ProfileId does, so call sites cannot mix Role Guids with other aggregates' ids.
// One id per concept: this file compiles into web-ids, which web-domain and web-contracts both
// reference, so the Role root, the role contracts and routes ({RoleId:RoleId}), the handlers and
// the SPA all use this type. On the wire it is the Guid string. The namespace is the slice's, so
// Features.Admin.Roles.Domain code sees it without a using.
// The authorization read ports (IRolePermissionStore, IRoleAgentScopeStore, IAgentScopeApproval)
// and the RoleIds constants carry RoleId too: TWA0009 is same-assembly only, and this type lives
// in web-ids, so platform and Features substrate code can name it without referencing the Roles
// slice.
// Empty is unguardable for default(T), so use IsEmpty at edges.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Roles;

[TypedId]
public readonly partial record struct RoleId;
