#region Purpose
// One Ctrl-K palette row: a page destination or a cataloged command, in a single shape.
#endregion

#region Design
// Rows hold strings only (Target is a URL or an ActionRosterEntry.Name), never the
// roster entry or page Type: CommandPaletteState clones on dispatch, and a plain record
// clones without dragging executor delegates along. The runner resolves Target at run time.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public enum CommandPaletteRowKind
{
  Page,

  Command
}

public sealed record CommandPaletteRow(string Name, string Description, CommandPaletteRowKind CommandPaletteRowKind, string Target);
