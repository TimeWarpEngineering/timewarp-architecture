#region Purpose
// Host the anonymous one-click form and the permission-protected mail inspection page.
#endregion

#region Design
// GET only presents a confirmation. The bearer token scopes the anonymous POST to one address.
// The administrator form uses the host antiforgery token and retains no recipient or exception.
#endregion

namespace TimeWarp.Architecture.Mail;

internal sealed class MailTestStatus
{
  public string Last { get; set; } = "No test sent";
}

internal static class MailEndpoints
{
  private const string AdminPath = "/mail/status";

  internal static void Validate(IServiceProvider serviceProvider)
  {
    using IServiceScope serviceScope = serviceProvider.CreateScope();
    IServiceProvider scopedServiceProvider = serviceScope.ServiceProvider;
    LiveEmailSender.Validate(scopedServiceProvider.GetRequiredService<IOptions<MailOptions>>().Value,
      scopedServiceProvider.GetRequiredService<IEmailSender>() is LiveEmailSender,
      scopedServiceProvider.GetRequiredService<IEmailSuppressionStore>().IsDurable &&
      scopedServiceProvider.GetRequiredService<IEmailOptOutStore>().IsDurable);
  }

  internal static void Map(WebApplication webApplication)
  {
    webApplication.MapPost(UnsubscribeEndpoint.Path, UnsubscribeAsync).WithOrder(-1).AllowAnonymous();
    webApplication.MapGet(AdminPath, Admin).RequireAuthorization(PermissionIds.AdminAccess);
    webApplication.MapPost(AdminPath, TestAsync).RequireAuthorization(PermissionIds.AdminAccess);
  }

  private static async Task<IResult> UnsubscribeAsync(HttpContext httpContext, IDataProtectionProvider dataProtectionProvider,
    IEmailOptOutStore emailOptOutStore, CancellationToken cancellationToken)
  {
    HttpRequest httpRequest = httpContext.Request;
    if (!httpRequest.HasFormContentType ||
        !string.Equals(httpRequest.ContentType?.Split(';')[0].Trim(), "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) ||
        (await httpRequest.ReadFormAsync(cancellationToken).ConfigureAwait(false))["List-Unsubscribe"] != "One-Click")
    {
      return Results.BadRequest();
    }

    string address;
    try
    {
      address = dataProtectionProvider.CreateProtector(UnsubscribeEndpoint.Purpose).Unprotect(httpRequest.Query["token"].ToString());
    }
    catch (System.Security.Cryptography.CryptographicException)
    {
      return Results.BadRequest();
    }

    await emailOptOutStore.OptOutAsync(address, cancellationToken).ConfigureAwait(false);
    return Results.Ok();
  }

  private static IResult Admin(HttpContext httpContext, IAntiforgery antiforgery, IOptions<MailOptions> options,
    IEmailSuppressionStore emailSuppressionStore, IEmailOptOutStore emailOptOutStore, MailTestStatus mailTestStatus)
  {
    MailOptions mailOptions = options.Value;
    AntiforgeryTokenSet antiforgeryTokenSet = antiforgery.GetAndStoreTokens(httpContext);
    return Results.Json(new MailAdminSummary(
      mailOptions.Sender ?? "Unconfigured", !string.IsNullOrWhiteSpace(mailOptions.FromAddress),
      mailOptions.Delivery ?? "Default", mailOptions.IsFenced, mailOptions.AllowedDomains.Count,
      mailOptions.AllowedAddresses.Count, emailSuppressionStore.IsDurable && emailOptOutStore.IsDurable,
      mailTestStatus.Last, antiforgeryTokenSet.FormFieldName, antiforgeryTokenSet.RequestToken!));
  }

  private static async Task<IResult> TestAsync(HttpContext httpContext, IAntiforgery antiforgery,
    IEmailSender emailSender, MailTestStatus mailTestStatus, CancellationToken cancellationToken)
  {
    if (!await antiforgery.IsRequestValidAsync(httpContext).ConfigureAwait(false))
    {
      return Results.BadRequest();
    }

    string outcome;
    try
    {
      string address = (await httpContext.Request.ReadFormAsync(cancellationToken).ConfigureAwait(false))["to"].ToString();
      EmailSendResult emailSendResult = await emailSender.SendAsync(
        new EmailMessage(address, "Mail delivery test", "This is a test message.", MailCategory.Transactional), cancellationToken)
        .ConfigureAwait(false);
      outcome = emailSendResult.EmailSendStatus.ToString();
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      outcome = "Failed";
    }

    mailTestStatus.Last = FormattableString.Invariant($"{DateTimeOffset.UtcNow:O} · {outcome}");
    return Results.LocalRedirect(httpContext.Request.PathBase + "/Admin/Mail");
  }
}
