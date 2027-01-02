#region Purpose
// Remember the administrator's place on this browser without changing any site setting.
#endregion

#region Design
// A null progress loads the bookmark. Only step ids and review metadata belong here.
// The server checklist always takes precedence over this untrusted navigation hint.
#endregion

namespace TimeWarp.Architecture.Features.Settings;

partial class SiteSettingsState
{
  public sealed record Bookmark(string Step, string[] Skipped, string? Finished = null);

  public Bookmark? SetupBookmark { get; private set; }
  public bool BookmarkUnavailable { get; private set; }

  public static class SetupProgressActionSet
  {
    [CommandPaletteOptOut("Remembers the current step of the open setup walkthrough.")]
    public sealed class Action : IBaseAction
    {
      public Action(string principal, Bookmark? bookmark)
      {
        Principal = principal;
        Bookmark = bookmark;
      }

      public string Principal { get; }
      public Bookmark? Bookmark { get; }
    }

    internal sealed class Handler(IStore store, ILocalStorageService localStorageService) : BaseHandler<Action>(store)
    {
      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        string key = $"setup.v1.{action.Principal}";
        SiteSettingsState.SetupBookmark = action.Bookmark;
        SiteSettingsState.BookmarkUnavailable = false;
        try
        {
          if (action.Bookmark is null)
          {
            SiteSettingsState.SetupBookmark = await localStorageService.GetItemAsync<Bookmark>(key, cancellationToken);
          }
          else
          {
            await localStorageService.SetItemAsync(key, action.Bookmark, cancellationToken);
          }
        }
        catch (Exception exception) when (exception is JSException or System.Text.Json.JsonException)
        {
          SiteSettingsState.BookmarkUnavailable = true;
        }
      }
    }
  }
}
