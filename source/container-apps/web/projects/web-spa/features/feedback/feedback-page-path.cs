#region Purpose
// Picks the app path a feedback filing records: the page the filer was on when they opened the form.
#endregion

#region Design
// Task 521. Feedback's form is its own route (/Feedback), so "the page the filer was on" is the
// newest visited address outside the feedback pages: NavigationHistory lists visits newest first
// and never truncates (RouteState.Routes does, on a repeat visit), and /Feedback and
// /Feedback/{id} are skipped. A filing
// from anywhere else (the Ask thumbs, an agent call) is the current page, which is the newest
// route already. Only the path is kept: the base URI is removed and the query string and fragment
// are cut, so a token or an email in a query value never leaves the browser. A path the server
// would refuse (SubmitFeedback.IsPagePath, for example too long or containing whitespace) becomes
// null so the filing still succeeds without it. Null too when no route outside feedback was
// visited (the form was opened directly).
// From: The app path to file: current unless it is a feedback page, else the newest of visited
// (absolute addresses, newest first) that is not. Null when none qualifies.
#endregion

namespace TimeWarp.Architecture.Features.Feedback;

public static class FeedbackPagePath
{
  public static string? From(Uri appBaseUri, Uri currentUri, IEnumerable<string> visited)
  {
    ArgumentNullException.ThrowIfNull(appBaseUri);
    ArgumentNullException.ThrowIfNull(currentUri);
    ArgumentNullException.ThrowIfNull(visited);
    IEnumerable<Uri> candidates = visited
      .Select(static address => Uri.TryCreate(address, UriKind.Absolute, out Uri? parsedUri) ? parsedUri : null)
      .OfType<Uri>()
      .Prepend(currentUri);
    foreach (Uri candidateUri in candidates)
    {
      string? path = PathOf(appBaseUri, candidateUri);
      if (path is not null && !IsFeedbackPage(path))
      {
        return SubmitFeedback.IsPagePath(path) ? path : null;
      }
    }

    return null;
  }

  public static string? PathOf(Uri appBaseUri, Uri addressUri)
  {
    ArgumentNullException.ThrowIfNull(appBaseUri);
    ArgumentNullException.ThrowIfNull(addressUri);
    if (!appBaseUri.IsBaseOf(addressUri))
    {
      return null;
    }

    string basePath = appBaseUri.AbsolutePath;
    string path = addressUri.AbsolutePath;
    string relative = path.StartsWith(basePath, StringComparison.OrdinalIgnoreCase) ? path[basePath.Length..] : path;
    return "/" + relative.TrimStart('/');
  }

  private static bool IsFeedbackPage(string path)
  {
    string feedback = FeedbackListPage.GetPageUrl();
    return string.Equals(path, feedback, StringComparison.OrdinalIgnoreCase)
      || path.StartsWith(feedback + "/", StringComparison.OrdinalIgnoreCase);
  }
}
