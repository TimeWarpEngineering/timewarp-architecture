#region Purpose
// Keep one browser's finite message history and synthetic inbound evidence together.
#endregion

#region Design
// A separate inbound address leaves the actual send and pickup file untouched. No verification
// ceremonies, business consumers or live transports belong to this inbox. Even a matching From
// remains unverified. Replay uses the original event key and cannot append another message.
#endregion

namespace TimeWarp.Architecture.Web.Server;

using static TimeWarp.Mail.Inbound.InboundReplyTrust;

internal sealed class MailSession
{
  private const int Limit = 32;
  private readonly InboundInbox InboundInbox = new();
  private readonly List<MailExplorer.Message> Messages = [];
  private static readonly SemaphoreSlim SemaphoreSlim = new(1);
  private readonly DateTimeOffset Expires = DateTimeOffset.UtcNow.AddMinutes(20);
  private string? Notice;

  internal static string Preview(string html)
  {
    string encoded = System.Net.WebUtility.HtmlEncode(html);
    foreach (string tag in new[] { "p", "b", "strong", "em", "i", "br", "ul", "li" })
    {
      encoded = encoded.Replace($"&lt;{tag}&gt;", $"<{tag}>", StringComparison.OrdinalIgnoreCase)
        .Replace($"&lt;/{tag}&gt;", $"</{tag}>", StringComparison.OrdinalIgnoreCase);
    }

    return encoded;
  }

  internal async Task CaptureAsync(EmailMessage emailMessage, string from, EmailSendResult emailSendResult)
  {
    await SemaphoreSlim.WaitAsync().ConfigureAwait(false);
    try
    {
      if (Messages.Count >= Limit || emailMessage.Body.Length + (long)(emailMessage.HtmlBody?.Length ?? 0) > 65536 ||
          emailMessage.Attachments.Length > 32 || emailMessage.References.Length > 32 ||
          new[] { emailMessage.To, emailMessage.Subject, emailMessage.ReplyTo, emailSendResult.MessageId, emailMessage.InReplyTo }
            .Concat(emailMessage.References).Concat(emailMessage.Attachments.Select(emailAttachment => emailAttachment.FileName + emailAttachment.MediaType))
            .Any(value => value?.Length > 1024))
      {
        Notice = "Capture limit reached or message too large. Clear to start again. Sends continue normally.";
        return;
      }

      AddOutbound(emailMessage, from, emailSendResult.MessageId!, "Development sender", emailSendResult.EmailSendStatus.ToString());
    }
    finally
    {
      SemaphoreSlim.Release();
    }
  }

  private void AddOutbound(EmailMessage emailMessage, string from, string messageId, string source, string outcome)
  {
    if (DateTimeOffset.UtcNow >= Expires) return;
    var id = Guid.NewGuid();
    EmailMessage simulationEmailMessage = InboundInbox.IssueReply(
      new EmailMessage(emailMessage.To, emailMessage.Subject, emailMessage.Body, MailCategory.Transactional),
      "demo.invalid", Purpose.ThreadText, id.ToString("N"), PrincipalId.New(), Expires);
    Messages.Add(new(id, null, DateTimeOffset.UtcNow, source, from, emailMessage.To, emailMessage.Subject,
      emailMessage.Body, emailMessage.HtmlBody is string html ? Preview(html) : null, emailMessage.ReplyTo, messageId, emailMessage.InReplyTo,
      [.. emailMessage.References], [.. emailMessage.Attachments.Select(emailAttachment =>
        $"{emailAttachment.FileName} · {emailAttachment.MediaType} · {emailAttachment.Bytes.Length} bytes")], outcome, simulationEmailMessage.ReplyTo));
  }

  internal async Task<MailExplorer.View> ExecuteAsync(MailExplorer.Request request)
  {
    await SemaphoreSlim.WaitAsync().ConfigureAwait(false);
    try
    {
      if (request.Action == "read") return Snapshot(Notice);
      if (request.Action == "replay" && Messages.Find(message => message.Key == request.Parent && message.Parent.HasValue) is { } replyMessage)
      {
        return await ReplayAsync(replyMessage, true).ConfigureAwait(false);
      }

      if (Messages.Count >= Limit) return Snapshot("Session full. Clear to start again.");
      if (request.Text is not { Length: > 0 and <= 8192 } || request.Address is not { Length: > 0 and <= 254 } ||
          request.Subject?.Length > 250)
      {
        return Snapshot("Enter a valid address and message.");
      }

      if (request.Action == "compose")
      {
        EmailMessage emailMessage = new(request.Address, request.Subject ?? "", request.Text, MailCategory.Transactional);
        AddOutbound(emailMessage, "demo@demo.invalid", $"<{Guid.NewGuid():N}@demo.invalid>", "Local compose", "Simulation only");
        return Snapshot(null);
      }

      if (request.Action == "reply" && Messages.Find(message => message.Key == request.Parent && message.Parent is null) is { } parentMessage)
      {
        string address = request.InvalidToken ? "reply+invalid@demo.invalid" : parentMessage.SimulationAddress!;
        var id = Guid.NewGuid();
        EmailMessage senderEmailMessage = new(request.Address, "Re: " + parentMessage.Subject, request.Text, MailCategory.Transactional);
        return await ReplayAsync(new(id, parentMessage.Key, DateTimeOffset.UtcNow, "Simulated reply", senderEmailMessage.To,
          address, senderEmailMessage.Subject, request.Text, null, null, $"<{id:N}@demo.invalid>", parentMessage.MessageId,
          [.. parentMessage.References, parentMessage.MessageId], [], "", null), false).ConfigureAwait(false);
      }

      return Snapshot("Message unavailable. Refresh and select a message.");
    }
    catch (ArgumentException)
    {
      return Snapshot("Check the address, subject and message.");
    }
    finally
    {
      SemaphoreSlim.Release();
    }
  }

  private MailExplorer.View Snapshot(string? notice) => new(true, true, [.. Messages], notice);

  private async Task<MailExplorer.View> ReplayAsync(MailExplorer.Message message, bool replay)
  {
    string key = message.Key.ToString("N");
    var inboundDelivery = InboundDelivery.Webhook("simulation", key, key);
    InboundInbox.Accept(inboundDelivery, true);
    Decision decision = new()
    {
      TransportAuthenticated = true, Provenance = Provenance.Webhook, DkimAlignment = DkimAlignment.Pass,
      DmarcVerdict = DmarcVerdict.Pass, TokenState = TokenState.Absent, Purpose = Purpose.None,
      AlignedFromAddrSpec = message.From
    };
    InboundMessage inboundMessage = new(message.MessageId, message.Text, decision, [], message.To.Split('@')[0],
      InReplyTo: message.InReplyTo, References: message.References);
    bool consumed = false;
    await InboundInbox.Replay(_ => Task.FromResult(inboundMessage), _ => consumed = true, (_, _) => false).ConfigureAwait(false);
    Disposition? disposition = InboundInbox.Effect(inboundDelivery)?.Disposition;
    if (replay) return Snapshot(consumed ? "Reprocessed locally." : $"Duplicate · {disposition} · no new effect.");
    string reason = disposition switch
    {
      Disposition.BrowserConfirmation => "Recognized address, unverified sender. No action taken.",
      Disposition.Rejected => "Invalid or expired reply token.",
      _ => "No business action available."
    };
    Messages.Add(message with { Outcome = $"{disposition} · {reason}" });
    return Snapshot(null);
  }
}
