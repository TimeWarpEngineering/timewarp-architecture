#region Purpose
// Bind one-click tokens to the host data-protection ring and the recipient.
#endregion

namespace TimeWarp.Architecture.Mail;

internal sealed class MailKeyRing;

internal sealed class UnsubscribeEndpoint(IDataProtectionProvider dataProtectionProvider, MailKeyRing? mailKeyRing = null) : IUnsubscribeEndpoint
{
  internal const string Path = "/Mail/Unsubscribe";
  internal const string Purpose = "Mail.OneClick.v1";

  public bool HasDurableKeyRing => mailKeyRing is not null;

  public Uri CreateUri(Uri publicBaseUrlUri, string address) =>
    new(publicBaseUrlUri.AbsoluteUri.TrimEnd('/') + Path + "?token=" +
      dataProtectionProvider.CreateProtector(Purpose).Protect(address));
}
