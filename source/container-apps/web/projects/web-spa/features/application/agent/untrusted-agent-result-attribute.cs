#region Purpose
// Marks a catalog action whose agent result can carry text a person wrote.
#endregion

#region Design
// Put it on the Action whose handler writes such a payload to AgentCallOutcome: a feedback list,
// item, or submit receipt that echoes the body, or a screenshot of the page. WebMcpToolHints
// publishes untrustedContentHint for that tool, so the browser agent treats the result as data and
// not as instructions. The marker sits beside the handler that writes the payload, so the two are
// read together. A result that carries only template-authored values (an id, a permalink,
// completed) does not take it.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class UntrustedAgentResultAttribute : Attribute;
