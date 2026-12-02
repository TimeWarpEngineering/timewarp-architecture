#region Purpose
// Walks from the test output directory to the repository root for the architecture-start tests.
#endregion

#region Design
// Both architecture-start test files use this walk. The marker is the solution file, so a copy
// of the loop cannot drift to a different sentinel.
#endregion

namespace TimeWarp.Architecture.Bootstrap;

internal static class ArchitectureStartRepo
{
  public static string RepoRoot()
  {
    string? root = AppContext.BaseDirectory;
    while (root is not null && !File.Exists(Path.Combine(root, "timewarp-architecture.slnx")))
    {
      root = Path.GetDirectoryName(root);
    }

    root.ShouldNotBeNull();
    return root;
  }
}
