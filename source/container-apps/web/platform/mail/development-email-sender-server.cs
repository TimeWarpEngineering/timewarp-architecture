#region Purpose
// Development IEmailSender: log every message and optionally drop it in a pickup directory.
#endregion

#region Design
// Registered only when Mail:Sender is "Development" (MailModule). No network and no secrets.
// Logging: To and Subject at Information, the body only at Debug so feedback text stays out of
// default telemetry. To is [PersonalData] and Body [SensitiveData] (task 344), so service-defaults
// redaction erases both before any provider or OTel export; read the pickup file for the real
// values. A non-empty Mail:PickupDirectory is created if needed and receives one .eml file per send with a fixed "From: no-reply@localhost" line. IO failures propagate so a
// misconfigured pickup is visible; the feedback handler turns them into EmailCopySent=false.
// An empty pickup directory still completes the send after the log. This sender opens no socket.
// A production provider replaces this registration; it needs a host, a credential, and a from-address.
#endregion

namespace TimeWarp.Architecture.Mail;

public sealed partial class DevelopmentEmailSender : IEmailSender
{
  private const string FromAddress = "no-reply@localhost";

  private readonly ILogger<DevelopmentEmailSender> Logger;
  private readonly MailOptions MailOptions;

  public DevelopmentEmailSender(ILogger<DevelopmentEmailSender> logger, IOptions<MailOptions> options)
  {
    Logger = logger;
    MailOptions = options.Value;
  }

  public async Task SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    cancellationToken.ThrowIfCancellationRequested();
    LogMail(Logger, emailMessage.To, emailMessage.Subject);
    LogMailBody(Logger, emailMessage.Body);

    if (string.IsNullOrWhiteSpace(MailOptions.PickupDirectory))
    {
      return;
    }

    Directory.CreateDirectory(MailOptions.PickupDirectory);
    string path = Path.Combine(
      MailOptions.PickupDirectory,
      $"{DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss.fff'Z'", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}.eml");
    string content =
      $"""
      From: {FromAddress}
      To: {emailMessage.To}
      Subject: {emailMessage.Subject}

      {emailMessage.Body}
      """;
    await File.WriteAllTextAsync(path, content, cancellationToken).ConfigureAwait(false);
  }

  [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Development mail to {To} subject {Subject}")]
  private static partial void LogMail(ILogger logger, [PersonalData] string to, string subject);

  [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Development mail body {Body}")]
  private static partial void LogMailBody(ILogger logger, [SensitiveData] string body);
}
