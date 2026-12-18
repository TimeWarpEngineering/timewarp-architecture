#region Purpose
// Server-side handler for GetAssistantIdentity: the stored assistant name and its Multiavatar.
#endregion

#region Design
// Reads ISiteSettingsStore (seed-on-read, task 254). A null read means the table is not migrated
// yet; the label then falls back to the default name rather than failing every page's Ask button.
// AvatarFor is the one place the avatar is made: MultiavatarGenerator.Generate seeded by the name,
// as GetProfile seeds by user id (task 149), so the same name always gets the same face.
// The endpoint is anonymous and called on every app load, and the avatar is a pure function of the
// name, so AvatarFor memoizes the last result. There is only one current name, so a single-entry
// cache suffices: an immutable (name, avatar) record in a static field, replaced with one atomic
// reference write. Concurrent misses may both generate, but they produce the same value, so either
// write is correct and no lock is needed.
// Enabled is SiteSettings.AssistantEnabled; a null read (table not migrated) reads as on, the default.
// AvatarFor: Deterministic Multiavatar SVG data URI seeded by the assistant name.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

using static TimeWarp.Architecture.Features.Settings.GetAssistantIdentity;

public sealed class GetAssistantIdentity
{
  public sealed class Handler : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    private readonly ISiteSettingsStore SiteSettingsStore;

    public Handler(ISiteSettingsStore siteSettingsStore)
    {
      SiteSettingsStore = siteSettingsStore;
    }

    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(
      Query request,
      CancellationToken cancellationToken)
    {
      _ = request;
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      string name = siteSettings?.AssistantName ?? AssistantNameRules.Default;
      return new Response(name, AvatarFor(name), siteSettings?.AssistantEnabled ?? true);
    }
  }

  private static AvatarEntry? LastAvatarEntry;

  public static string AvatarFor(string name)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    AvatarEntry? lastAvatarEntry = Volatile.Read(ref LastAvatarEntry);
    if (lastAvatarEntry is not null && string.Equals(lastAvatarEntry.Name, name, StringComparison.Ordinal))
    {
      return lastAvatarEntry.Avatar;
    }

    string svg = MultiavatarGenerator.Generate(name);
    string avatar = "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
    Volatile.Write(ref LastAvatarEntry, new AvatarEntry(name, avatar));
    return avatar;
  }

  private sealed record AvatarEntry(string Name, string Avatar);
}
