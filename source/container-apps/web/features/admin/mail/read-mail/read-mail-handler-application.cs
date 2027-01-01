#region Purpose
// Inspect mail delivery settings.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail.Application;

using static TimeWarp.Architecture.Features.Admin.Mail.ReadMail;

public sealed partial class ReadMail
{
  public class Handler(IOptions<MailOptions> options, IEmailSuppressionStore emailSuppressionStore,
    IEmailOptOutStore emailOptOutStore, MailTestStatus mailTestStatus)
    : IRequestHandler<Query, OneOf<Response, SharedProblemDetails>>
  {
    public ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Query query, CancellationToken cancellationToken)
    {
      MailOptions mailOptions = options.Value;
      return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new Response(
        mailOptions.Sender ?? "Unconfigured", !string.IsNullOrWhiteSpace(mailOptions.FromAddress),
        mailOptions.Sender == MailOptions.DevelopmentSender, mailOptions.Delivery ?? "Default",
        mailOptions.IsFenced, mailOptions.AllowedDomains.Count, mailOptions.AllowedAddresses.Count,
        emailSuppressionStore.IsDurable && emailOptOutStore.IsDurable, mailTestStatus.LastResponse));
    }
  }
}
