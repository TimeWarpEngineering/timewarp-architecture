#region Purpose
// Apply recipient and category policy before handing mail to a keyed live provider.
#endregion

#region Design
// An adapter verifies provider-managed handling per message. Only the host can supply an
// application link backed by its persistent key ring. Feedback consumes quota at dispatch.
#endregion

namespace TimeWarp.Mail;

public interface ILiveEmailTransport : IEmailSender
{
  bool ManagesUnsubscribe(EmailMessage emailMessage);
}

public interface IUnsubscribeEndpoint
{
  bool HasDurableKeyRing { get; }
  Uri CreateUri(Uri publicBaseUrlUri, string address);
}

public sealed class FeedbackMailLimit
{
  private readonly Dictionary<string, DateTimeOffset> Next = new(StringComparer.OrdinalIgnoreCase);

  internal bool TryAcquire(string address)
  {
    lock (Next)
    {
      DateTimeOffset now = DateTimeOffset.UtcNow;
      if (Next.TryGetValue(address, out DateTimeOffset next) && now < next)
      {
        return false;
      }

      if (Next.Count >= 1024)
      {
        foreach (string expired in Next.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToArray())
        {
          Next.Remove(expired);
        }
      }

      Next[address] = now.AddMinutes(1);
      return true;
    }
  }
}

public sealed class LiveEmailSender(
  ILiveEmailTransport liveEmailTransport,
  MailOptions mailOptions,
  IEmailSuppressionStore emailSuppressionStore,
  IEmailOptOutStore emailOptOutStore,
  IUnsubscribeEndpoint unsubscribeEndpoint,
  FeedbackMailLimit feedbackMailLimit) : IEmailSender
{
  public static void Validate(MailOptions mailOptions, bool live, bool durable)
  {
    ArgumentNullException.ThrowIfNull(mailOptions);
    if (!mailOptions.IsFenced && !durable)
    {
      throw new InvalidOperationException("Unrestricted mail requires durable suppression and opt-out stores.");
    }

    if (live && mailOptions.IsFenced &&
        (string.IsNullOrWhiteSpace(mailOptions.FenceDirectory) ||
         (!string.IsNullOrWhiteSpace(mailOptions.PickupDirectory) &&
          string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(mailOptions.FenceDirectory)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(mailOptions.PickupDirectory)), StringComparison.OrdinalIgnoreCase))))
    {
      throw new InvalidOperationException("Set Mail:FenceDirectory to an inspection directory separate from Mail:PickupDirectory.");
    }
  }

  public async Task<EmailSendResult> SendAsync(EmailMessage emailMessage, CancellationToken cancellationToken = default)
  {
    ArgumentNullException.ThrowIfNull(emailMessage);
    cancellationToken.ThrowIfCancellationRequested();
    string address = emailMessage.To;
    if (mailOptions.IsFenced && !Allowed(address))
    {
      string directory = mailOptions.FenceDirectory!;
      Directory.CreateDirectory(directory);
      await File.WriteAllTextAsync(Path.Combine(directory, $"{Guid.NewGuid():N}.txt"),
        $"To: {address}\r\nSubject: {emailMessage.Subject}\r\n\r\n{emailMessage.Body}", cancellationToken).ConfigureAwait(false);
      return new(EmailSendStatus.Fenced, null);
    }

    bool transactional = emailMessage.MailCategory == MailCategory.Transactional;
    if (await emailSuppressionStore.IsSuppressedAsync(address, cancellationToken).ConfigureAwait(false) ||
        (!transactional && await emailOptOutStore.IsOptedOutAsync(address, cancellationToken).ConfigureAwait(false)))
    {
      return new(EmailSendStatus.Suppressed, null);
    }

    Uri? originUri = mailOptions.PublicBaseUrlUri;
    bool https = originUri is { IsAbsoluteUri: true, Scheme: "https", Query: "", Fragment: "", UserInfo: "" };
    bool managed = !transactional && liveEmailTransport.ManagesUnsubscribe(emailMessage);
    NonTransactionalSendGuard.RequireUnsubscribePath(emailMessage.MailCategory, unsubscribeEndpoint.HasDurableKeyRing, https, managed);
    if (!transactional && !managed)
    {
      emailMessage = emailMessage.WithUnsubscribe(unsubscribeEndpoint.CreateUri(originUri!, address));
    }

    if (emailMessage.IsFeedback && !feedbackMailLimit.TryAcquire(address))
    {
      return new(EmailSendStatus.Suppressed, null);
    }

    return await liveEmailTransport.SendAsync(emailMessage, cancellationToken).ConfigureAwait(false);
  }

  private bool Allowed(string address)
  {
    string domain = address[(address.IndexOf('@', StringComparison.Ordinal) + 1)..];
    return domain.Length <= 253 && domain.Split('.').All(label =>
      label.Length is > 0 and <= 63 && label[0] != '-' && label[^1] != '-' &&
      label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')) &&
      (mailOptions.AllowedDomains.Contains(domain, StringComparer.OrdinalIgnoreCase) ||
       mailOptions.AllowedAddresses.Contains(address, StringComparer.OrdinalIgnoreCase));
  }
}
