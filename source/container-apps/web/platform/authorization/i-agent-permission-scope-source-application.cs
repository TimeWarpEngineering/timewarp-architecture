#region Purpose
// Web-only port: held agent-token scopes for permission expansion (avoids dual-host type collision).
#endregion

#region Design
// Task 182-006 smoke fix: PermissionEvaluator must not depend on IAgentCallerContext in Features
// tests compiled under JARIBU_MULTI (web-jaribu-tests + timewarp-testing references both
// web-application and api-application, each defining IAgentCallerContext / AgentCaller in
// TimeWarp.Architecture.Abstractions → CS0433). This interface lives only in the web
// platform/authorization cluster (compiled into web-application only). Host adapter
// AgentCallerPermissionScopeSource maps IAgentCallerContext → this port. Host-free tests
// implement fakes without referencing the dual-host types.
// Null return = no ambient agent caller or PrincipalId mismatch (fail-closed for evaluator).
// GetHeldScopesFor: Scopes for principalId when ambient agent-token caller matches; otherwise null.
#endregion

namespace TimeWarp.Architecture.Authorization;

using TimeWarp.Identity;

public interface IAgentPermissionScopeSource
{
  IReadOnlyList<string>? GetHeldScopesFor(PrincipalId principalId);
}
