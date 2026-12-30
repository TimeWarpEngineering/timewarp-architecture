#region Purpose
// Compare a fresh home directory with the administrator's preview before applying selected rows.
#endregion

#region Design
// An opaque preview key binds the original choices to the actor and tenant. Read Graph outside
// the write transaction. Recompute local changes inside it, including on a database retry.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed partial class DirectorySync(DirectoryStore directoryStore, DirectoryAccounts directoryAccounts, DirectoryReader directoryReader,
  IOptions<EntraAuthenticationOptions> options, ISiteSettingsStore siteSettingsStore, TimeProvider timeProvider, IMemoryCache memoryCache, ILogger<DirectorySync> logger)
{
  [LoggerMessage(Level = LogLevel.Warning, Message = "Directory sync failed with {FailureType}, HTTP {StatusCode}, SQLSTATE {SqlState}")]
  private static partial void LogFailureDetails(ILogger logger, string failureType, HttpStatusCode? statusCode, string? sqlState);

  internal static void LogFailure(ILogger logger, Exception exception)
  {
    Exception causeException = exception.GetBaseException();
    LogFailureDetails(logger,
      causeException.GetType().Name, (exception as HttpRequestException)?.StatusCode, (causeException as System.Data.Common.DbException)?.SqlState);
  }

  internal sealed record View(DirectorySnapshot DirectorySnapshot, List<DirectoryRow>? Rows = null,
    string? Notice = null, string? Revision = null, bool PermissionMissing = false);

  internal async Task<View> ExecuteAsync(PrincipalId actorPrincipalId, string action, string? revision,
    HashSet<Guid> selected, CancellationToken cancellationToken)
  {
    DirectorySnapshot initialDirectorySnapshot = await directoryStore.ReadAsync(cancellationToken);
    string Key(string? value) => $"directory/{options.Value.HomeTenantId}/{actorPrincipalId}/{value}";
    List<DirectoryRow>? preview = null;
    if (action is not ("preview" or "apply") ||
        (action == "apply" && (!memoryCache.TryGetValue(Key(revision), out preview) || preview is null)))
    {
      return new(initialDirectorySnapshot, Notice: "This preview expired. Read people again.");
    }

    if (!await EntraSignInOffer.IsOfferedAsync(options.Value, siteSettingsStore, cancellationToken))
      return new(initialDirectorySnapshot, Notice: "Microsoft 365 sign-in is off.");

    List<DirectoryPerson> people;
    try
    {
      people = await directoryReader.ReadAsync(options.Value, cancellationToken);
    }
    catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
      exception is HttpRequestException or IOException or JsonException or InvalidOperationException or
        FormatException or KeyNotFoundException or OperationCanceledException)
    {
      LogFailure(logger, exception);
      if (exception is HttpRequestException { StatusCode: HttpStatusCode.Forbidden })
      {
        return new(initialDirectorySnapshot, PermissionMissing: true,
          Notice: "Graph permission is missing. Ask a tenant administrator to grant consent for User.Read.All (Application).");
      }

      return new(initialDirectorySnapshot, Notice: exception is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized }
        ? "Microsoft refused the app credential. Check the app registration and replace the sign-in secret if it expired."
        : "Microsoft did not return the complete directory. Try Read people again later.");
    }

    if (preview is null)
    {
      List<DirectoryRow> rows = await directoryAccounts.CompareAsync(initialDirectorySnapshot, people, cancellationToken);
      string id = Guid.NewGuid().ToString("N");
      memoryCache.Set(Key(id), rows, TimeSpan.FromMinutes(20));
      return new(initialDirectorySnapshot, rows, Revision: id);
    }

    View? view = null;
    await directoryStore.RunAsync(async directorySnapshot =>
    {
      if (!await EntraSignInOffer.IsOfferedAsync(options.Value, siteSettingsStore, cancellationToken)) return false;
      var current = (await directoryAccounts.CompareAsync(directorySnapshot, people, cancellationToken))
        .ToDictionary(directoryRow => directoryRow.DirectoryPerson.Id);
      foreach (DirectoryRow directoryRow in current.Values)
      {
        if (directoryRow is { Excluded: true, PreviousDirectoryProfile: { } previousDirectoryProfile })
          directorySnapshot.Profiles[directoryRow.DirectoryPerson.Id] = previousDirectoryProfile with { Included = false };
      }

      List<DirectoryRow> apply = [];
      List<string> stale = [];
      foreach (DirectoryRow directoryRow in preview.Where(directoryRow => directoryRow.DirectoryChange != DirectoryChange.Skipped))
      {
        Guid key = directoryRow.DirectoryPerson.Id;
        bool ticked = selected.Contains(key);
        if (current.GetValueOrDefault(key) != directoryRow)
        {
          if (ticked) stale.Add(directoryRow.DirectoryPerson.DisplayName ?? directoryRow.DirectoryPerson.UserPrincipalName ?? key.ToString());
          continue;
        }

        if (directoryRow.DirectoryChange is DirectoryChange.New or DirectoryChange.Lock)
        {
          HashSet<Guid> omitted = directoryRow.DirectoryChange == DirectoryChange.New ? directorySnapshot.OmitNew : directorySnapshot.OmitLock;
          if (ticked) omitted.Remove(key);
          else omitted.Add(key);
        }

        if (ticked) apply.Add(directoryRow);
      }

      DirectoryRun directoryRun = await directoryAccounts.ApplyAsync(directorySnapshot, apply, timeProvider.GetUtcNow(),
        actorPrincipalId, preview.Count - apply.Count, cancellationToken);
      directorySnapshot.History.Insert(0, directoryRun);
      if (directorySnapshot.History.Count > 50) directorySnapshot.History.RemoveAt(50);
      string notice = stale.Count == 0 ? "Applied the reviewed selection." :
        $"Changed since preview and left untouched: {string.Join(", ", stale)}. Read people again.";
      if (directoryRun.Refused > 0) notice += " The lock guard refused a change. Check the last administrator.";
      view = new(directorySnapshot, Notice: notice);
      return true;
    }, cancellationToken);
    memoryCache.Remove(Key(revision));
    return view ?? new(initialDirectorySnapshot, Notice: "Microsoft 365 sign-in is off.");
  }
}
