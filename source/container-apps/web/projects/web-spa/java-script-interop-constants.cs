#region Purpose
// Names of JS interop functions as constants, so C# callers and the wwwroot/js implementations agree on a single string.
#endregion

#region Design
// DownloadFileFromStreamFunction: The name of the JavaScript function to download a file from a
// stream. This constant must match the function name defined in your JavaScript file. JavaScript
// file location: _content/TimeWarp.State.Plus/js/download-file.js
#endregion

namespace TimeWarp.Architecture;

internal static class JavaScriptInteropConstants
{
  public const string DownloadFileFromStreamFunction = "downloadFileFromStream";
}
