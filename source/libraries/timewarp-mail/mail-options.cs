#region Purpose
// Configures the sender, From address and display name, pickup, public origin, delivery fence and allowlists.
#endregion

#region Design
// FromAddress and FromDisplayName belong to the configured sender so individual messages cannot
// override the sender identity. Both setters reject CR and LF. Development pickup ignores these
// settings and always writes From: no-reply@localhost.
// Section "Mail". Sender "Development" selects local logging. Other ids select a keyed ILiveEmailTransport.
// An absent adapter leaves mail unconfigured. Only exact Delivery "Unrestricted" removes the live
// fence. Missing Delivery is fenced. AllowedDomains and AllowedAddresses bypass the inspection
// sink for exact matches. Fenced live senders require a FenceDirectory distinct from PickupDirectory.
// PickupDirectory empty or absent means log only. PublicBaseUrl, when set,
// is the absolute origin used for emailed permalinks (see HttpAppBaseUrlAccessor); it is a Uri
// (CA1056) and the configuration binder parses it from the string value. No credentials and no
// vendor fields live here. An adapter keeps its own section.
#endregion

namespace TimeWarp.Mail;

public sealed class MailOptions
{
  public const string SectionName = "Mail";
  public const string DevelopmentSender = "Development";

  public string? FromAddress
  {
    get;
    set => field = value is null ? null : EmailMessage.Header(value, nameof(FromAddress));
  }

  public string? FromDisplayName
  {
    get;
    set => field = value is null ? null : EmailMessage.Header(value, nameof(FromDisplayName));
  }

  public string? Sender { get; set; }
  public string? PickupDirectory { get; set; }
  public string? Delivery { get; set; }
  public string? FenceDirectory { get; set; }
  public System.Collections.ObjectModel.Collection<string> AllowedDomains { get; } = [];
  public System.Collections.ObjectModel.Collection<string> AllowedAddresses { get; } = [];
  public bool IsFenced => !string.Equals(Delivery, "Unrestricted", StringComparison.Ordinal);
  [ConfigurationKeyName("PublicBaseUrl")]
  public Uri? PublicBaseUrlUri { get; set; }
}
