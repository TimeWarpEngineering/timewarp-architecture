#region Purpose
// Send a transactional mail test.
#endregion

namespace TimeWarp.Architecture.Features.Admin.Mail.Application;

using static TimeWarp.Architecture.Features.Admin.Mail.SendTestMail;

public sealed partial class SendTestMail
{
  public class Handler(IEmailSender emailSender, MailTestStatus mailTestStatus)
    : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    public async ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      string outcome;
      try
      {
        EmailSendResult emailSendResult = await emailSender.SendAsync(
          new EmailMessage(command.Recipient, "Mail delivery test", "This is a test message.", MailCategory.Transactional),
          cancellationToken).ConfigureAwait(false);
        outcome = emailSendResult.EmailSendStatus.ToString();
      }
      catch (Exception exception) when (exception is not OperationCanceledException)
      {
        outcome = "Failed";
      }

      Response response = new(DateTimeOffset.UtcNow, outcome);
      mailTestStatus.LastResponse = response;
      return response;
    }
  }
}
