#region Purpose
// Header name used to carry a file name on a raw-body upload.
#endregion

#region Design
// The body is the file, so the name cannot live in multipart disposition. One header keeps
// the client and the server binder on the same wire contract.
#endregion

namespace TimeWarp.Foundation.Features;

public static class FileUploadHeaders
{
  public const string FileName = "X-File-Name";
}
