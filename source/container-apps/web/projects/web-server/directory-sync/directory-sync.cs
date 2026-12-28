#region Purpose
// Drive the manual preview, consent recovery, hourly schedule and explicit mass-lock approval.
#endregion

#region Design
// Re-read and compare the preview revision before accepting exclusions. A brake approval
// covers only its exact survivor set. Scheduled jobs never recover a stopped run themselves.
#endregion

namespace TimeWarp.Architecture.Web.Server;

internal sealed class DirectorySync(DirectoryStore directoryStore, DirectoryAccounts directoryAccounts, DirectoryReader directoryReader,
  IOptions<EntraAuthenticationOptions> options, ISiteSettingsStore siteSettingsStore, TimeProvider timeProvider)
{
  internal sealed record View(DirectorySnapshot DirectorySnapshot, List<DirectoryRow>? Rows = null, string? Notice = null);

  internal async Task<View> ExecuteAsync(string action, string? revision, HashSet<Guid> excluded, CancellationToken cancellationToken)
  {
    View? view = null;
    await directoryStore.RunAsync(async directorySnapshot =>
    {
      view = new(directorySnapshot);
      DateTimeOffset now = timeProvider.GetUtcNow();
      if (!await EntraSignInOffer.IsOfferedAsync(options.Value, siteSettingsStore, cancellationToken)) return false;
      if (action == "off")
      {
        directorySnapshot.DirectoryPhase = DirectoryPhase.Off;
        directorySnapshot.Revision = null;
        directorySnapshot.Pending = [];
        return true;
      }

      bool allowed = (directorySnapshot.DirectoryPhase, action) switch
      {
        (DirectoryPhase.On, "hourly") => now >= directorySnapshot.Next,
        (DirectoryPhase.On, "now") => true,
        (DirectoryPhase.Brake, "approve") => revision == directorySnapshot.Revision && revision is not null,
        (DirectoryPhase.Ready or DirectoryPhase.On, "confirm") => revision == directorySnapshot.Revision && revision is not null,
        (_, "preview") => true,
        _ => false
      };
      if (!allowed)
      {
        view = new(directorySnapshot, Notice: "The state changed. Review it before continuing.");
        return false;
      }

      List<DirectoryPerson> people;
      try
      {
        people = await directoryReader.ReadAsync(options.Value, cancellationToken);
      }
      catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
        exception is HttpRequestException or IOException or JsonException or InvalidOperationException or
          FormatException or KeyNotFoundException or OperationCanceledException)
      {
        const string notice = "The directory read failed. No accounts changed.";
        if (exception is HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized } httpRequestException)
        {
          directorySnapshot.DirectoryPhase = httpRequestException.StatusCode == HttpStatusCode.Unauthorized ? DirectoryPhase.SecretExpired :
            directorySnapshot.DirectoryPhase is DirectoryPhase.Off or DirectoryPhase.Waiting ? DirectoryPhase.Waiting : DirectoryPhase.PermissionLost;
          directorySnapshot.Revision = null;
        }

        if (directorySnapshot.DirectoryPhase == DirectoryPhase.On) directorySnapshot.Next = now.AddHours(1);
        Record(directorySnapshot, new(now, 0, 0, 0, 0, 0, 0, [], notice));
        view = new(directorySnapshot, Notice: notice);
        return true;
      }

      if (!await EntraSignInOffer.IsOfferedAsync(options.Value, siteSettingsStore, cancellationToken)) return false;
      List<DirectoryRow> rows = await directoryAccounts.CompareAsync(people, cancellationToken);
      if (action is "preview" or "confirm")
      {
        string digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(rows)));
        if (action == "preview" || digest != revision)
        {
          if (directorySnapshot.DirectoryPhase != DirectoryPhase.On) directorySnapshot.DirectoryPhase = DirectoryPhase.Ready;
          directorySnapshot.Revision = digest;
          view = new(directorySnapshot, rows, action == "confirm" ? "The directory changed. Review the new preview." : null);
          return true;
        }

        directorySnapshot.Excluded.ExceptWith(rows.Where(directoryRow => directoryRow.Reason is null).Select(directoryRow => directoryRow.DirectoryPerson.Id));
        directorySnapshot.Excluded.UnionWith(excluded);
      }

      Record(directorySnapshot, await directoryAccounts.ApplyAsync(directorySnapshot, rows, now, action == "approve", cancellationToken));
      directorySnapshot.Revision = directorySnapshot.DirectoryPhase == DirectoryPhase.Brake ? Guid.NewGuid().ToString() : null;
      return true;
    }, cancellationToken);
    return view!;
  }

  private static void Record(DirectorySnapshot directorySnapshot, DirectoryRun directoryRun)
  {
    directorySnapshot.History.Insert(0, directoryRun);
    if (directorySnapshot.History.Count > 50) directorySnapshot.History.RemoveAt(50);
  }
}

internal sealed partial class DirectorySchedule(IServiceScopeFactory serviceScopeFactory, TimeProvider timeProvider, ILogger<DirectorySchedule> logger) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    using PeriodicTimer periodicTimer = new(TimeSpan.FromMinutes(1), timeProvider);
    while (await periodicTimer.WaitForNextTickAsync(stoppingToken))
    {
      try
      {
        await using AsyncServiceScope asyncServiceScope = serviceScopeFactory.CreateAsyncScope();
        IServiceProvider serviceProvider = asyncServiceScope.ServiceProvider;
        if (!DirectoryPage.Configured(serviceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value)) continue;
        DirectorySnapshot directorySnapshot = await serviceProvider.GetRequiredService<DirectoryStore>().ReadAsync(stoppingToken);
        if (directorySnapshot.DirectoryPhase == DirectoryPhase.On && directorySnapshot.Next <= timeProvider.GetUtcNow())
          await serviceProvider.GetRequiredService<DirectorySync>().ExecuteAsync("hourly", null, [], stoppingToken);
      }
      catch (Exception) when (!stoppingToken.IsCancellationRequested)
      {
        LogFailure(logger);
      }
    }
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Directory synchronization could not complete. Check storage and run status.")]
  private static partial void LogFailure(ILogger logger);
}
