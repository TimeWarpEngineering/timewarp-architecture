#region Purpose
// Names of JS interop functions as constants, so C# callers and the wwwroot/js implementations agree on a single string.
#endregion

namespace TimeWarp.Architecture;

/// <summary>
/// Contains constants for JavaScript interop functions.
/// </summary>
internal static class JavaScriptInteropConstants
{
  /// <summary>
  /// The name of the JavaScript function to download a file from a stream.
  /// This constant must match the function name defined in your JavaScript file.
  /// JavaScript file location: _content/TimeWarp.State.Plus/js/download-file.js
  /// </summary>
  public const string DownloadFileFromStreamFunction = "downloadFileFromStream";
}
