#region Purpose
// Nuru group base: all `dev db *` subcommands inherit this prefix.
#endregion

#region Design
// [NuruRouteGroup] on an abstract base,
// single-literal [NuruRoute] on each command class. Flat alias `db-update` stays outside the group.
// Live AppHost verbs: update / drop / reset / status. Scaffolding: add-migration (design-time
// `dotnet ef`, no running AppHost). Teardown: nuke (stops the AppHost and deletes its volumes;
// reset keeps the volume and wipes inside the running server).
// Internal. Nuru's generator and the command subclasses in this assembly are the only readers.
#endregion

namespace DevCli.Commands;

using TimeWarp.Nuru;

/// <summary>Base for <c>dev db …</c> commands.</summary>
[NuruRouteGroup("db", Description = "Database: scaffold migrations, apply/drop/reset/status via the running AppHost, nuke volumes")]
internal abstract class DbGroup;
