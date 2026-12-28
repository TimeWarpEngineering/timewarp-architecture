#region Purpose
// Keep simulated Git paths in the classifier tests aligned with the expected push exclusion.
// These inputs never resolve a file in the checkout.
#endregion

namespace DevCliTests;

internal static class WorkflowPathFixture
{
  internal const string KanbanExclusion = "!kanban/**";
  internal static readonly string KanbanPrefix = KanbanExclusion[1..^2];
}
