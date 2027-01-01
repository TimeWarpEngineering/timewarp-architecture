#region Purpose
// Read a local mailbox fixture without granting any authority to sender-supplied headers.
#endregion

#region Design
// MIME parsing is local. Only the plain body is eligible. HTML-only and malformed input yield
// empty text. Attachment ordinals are local references and leave the cursor blocked until resolved.
#endregion

namespace TimeWarp.Mail.Inbound;

public sealed class DevelopmentEmlIntake(InboundInbox inboundInbox)
{
  public void Import(string mailboxId, uint uidValidity, uint uid, Stream stream)
  {
    var inboundDelivery = InboundDelivery.Mailbox(mailboxId, uidValidity, uid);
    InboundMessage inboundMessage = Read(stream);
    inboundInbox.StartScan(mailboxId, uidValidity);
    inboundInbox.Accept(inboundDelivery, true);
    inboundInbox.Record(inboundDelivery, inboundMessage);
    inboundInbox.DecideStored(inboundDelivery);
  }

  public static InboundMessage Read(Stream stream)
  {
    ArgumentNullException.ThrowIfNull(stream);
    Decision decision = new()
    {
      TransportAuthenticated = true,
      Provenance = Provenance.MailboxScan,
      DkimAlignment = DkimAlignment.Missing,
      DmarcVerdict = DmarcVerdict.Missing,
      TokenState = TokenState.Absent,
      Purpose = Purpose.None,
    };
    try
    {
      var mimeMessage = MimeMessage.Load(stream);
      string[] attachments = mimeMessage.Attachments.Select((_, index) => FormattableString.Invariant($"part-{index}")).ToArray();
      return new InboundMessage(mimeMessage.Headers[HeaderId.MessageId], mimeMessage.TextBody ?? "", decision, attachments);
    }
    catch (Exception exception) when (exception is FormatException or IOException or ArgumentException or NotSupportedException)
    {
      return new InboundMessage(null, "", decision, []);
    }
  }
}
