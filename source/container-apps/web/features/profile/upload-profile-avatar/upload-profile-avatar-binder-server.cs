#region Purpose
// Binds a raw-body avatar upload to UploadProfileAvatar.Command.
#endregion

#region Design
// FastEndpoints model binding is replaced by IRequestBinder. The body is the file. Content-Type
// is copied with any charset stripped, and the handler does not trust it. The file name is
// unused; a missing header becomes "avatar" so IFileUploadRequest still has a value.
#endregion

namespace TimeWarp.Architecture.Features.Profiles;

internal sealed class UploadProfileAvatarBinder : IRequestBinder<UploadProfileAvatar.Command>
{
  public ValueTask<UploadProfileAvatar.Command> BindAsync(BinderContext context, CancellationToken cancellationToken)
  {
    cancellationToken.ThrowIfCancellationRequested();
    HttpRequest httpRequest = context.HttpContext.Request;
    string contentType = httpRequest.ContentType ?? string.Empty;
    int semicolon = contentType.IndexOf(';', StringComparison.Ordinal);
    if (semicolon >= 0)
    {
      contentType = contentType[..semicolon];
    }

    UploadProfileAvatar.Command command = new()
    {
      FileName = "avatar",
      ContentType = contentType.Trim(),
      ContentStream = httpRequest.Body,
    };
    return ValueTask.FromResult(command);
  }
}
