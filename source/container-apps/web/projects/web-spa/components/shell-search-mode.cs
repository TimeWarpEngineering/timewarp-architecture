#region Purpose
// What the shell app-bar search slot renders.
#endregion

#region Design
// Palette is the default: the read-only field that opens the command palette.
// Hidden removes that field. Custom renders the page's Search fragment in the
// same slot. Ctrl-K stays registered in every mode; only the visible field changes.
// The shell does not interpret custom search text.
#endregion

namespace TimeWarp.Architecture;

public enum ShellSearchMode
{
  Palette = 0,

  Hidden = 1,

  Custom = 2,
}
