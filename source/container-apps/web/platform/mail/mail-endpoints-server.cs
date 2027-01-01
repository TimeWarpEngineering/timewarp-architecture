#region Purpose
// Host the anonymous one-click form and validate delivery configuration.
#endregion

#region Design
// GET only presents a confirmation. The bearer token scopes the anonymous POST to one address.
// Only the visible confirmation form redirects to a result. Mailbox clients receive an empty 200.
#endregion

namespace TimeWarp.Architecture.Mail;

internal static class MailEndpoints
{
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
  }

  private static async Task<IResult> UnsubscribeAsync(HttpContext httpContext, IDataProtectionProvider dataProtectionProvider,
    IEmailOptOutStore emailOptOutStore, CancellationToken cancellationToken)
  {
    HttpRequest httpRequest = httpContext.Request;
    if (!httpRequest.HasFormContentType)
    {
      return Results.BadRequest();
    }

    IFormCollection formCollection = await httpRequest.ReadFormAsync(cancellationToken).ConfigureAwait(false);
    bool human = formCollection["confirm"] == "unsubscribe";
    if (!human && formCollection["List-Unsubscribe"] != "One-Click")
    {
      return Results.BadRequest();
    }

    string path = httpRequest.PathBase + UnsubscribeEndpoint.Path;
    string address;
    try
    {
      address = dataProtectionProvider.CreateProtector(UnsubscribeEndpoint.Purpose).Unprotect(httpRequest.Query["token"].ToString());
    }
    catch (System.Security.Cryptography.CryptographicException)
    {
      return human ? Results.LocalRedirect(path + "?result=invalid") : Results.BadRequest();
    }

    await emailOptOutStore.OptOutAsync(address, cancellationToken).ConfigureAwait(false);
    return human ? Results.LocalRedirect(path + "?result=success") : Results.Ok();
  }
}
