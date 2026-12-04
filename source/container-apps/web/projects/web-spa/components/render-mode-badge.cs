#region Purpose
// What the shell footer shows for the current Blazor render mode: an icon, a tooltip heading,
// a plain sentence, and the accessible label built from both.
#endregion

#region Design
// Keyed on RendererInfo.Name. Static, Server, and WebAssembly map to FluentUI Regular Size16
// icons (Document, Server, DeveloperBoard). Under InteractiveAuto a cold load moves through all
// three, so none of them is a warning and none carries a status colour. Any other name (a future
// renderer, a test renderer) has no icon and no sentence; the footer prints the name as text.
// Label is the aria-label and the tooltip's words, so assistive tech and hover read the same.
#endregion

namespace TimeWarp.Architecture.Components;

public sealed record RenderModeBadge(string Name, Icon? Icon, string? Description)
{
  public string Heading => $"Rendering: {Name}";

  public string Label => Description is null ? Name : $"{Heading}. {Description}";

  public static RenderModeBadge For(string name) => name switch
  {
    "Static" => new(name, new Icons.Regular.Size16.Document(), "Pre-rendered page, not yet interactive."),
    "Server" => new(name, new Icons.Regular.Size16.Server(), "Running on the server over a live connection."),
    "WebAssembly" => new(name, new Icons.Regular.Size16.DeveloperBoard(), "Running in your browser."),
    _ => new(name, null, null),
  };
}
