#region Purpose
// A running Compose project as `compose ls --format json` reports it.
#endregion

#region Design
// Parsed by DeployCompose.ParseComposeProjects.
#endregion

namespace DevCli.Services;

internal sealed record ComposeProject(string Name, string Status, IReadOnlyList<string> ConfigFiles);
