#region Purpose
// Server-side handler that relays forwarded browser console entries into ILogger (category Web.Spa.Browser).
#endregion

#region Design
// Order: a 404 environment gate, fail-closed, then a 429 rate limit, then redact and log, then the accepted count.
// The shared SharedProblemDetails Status drives the HTTP status in the generated endpoint.
// Entries are logged with a structured template (source / page path / message as separate
// attributes) via the LoggerMessage generator; level is mapped from the browser level string.
// The 404 body is generic (no hint the feature exists). PagePath is single-line: CR/LF become spaces
// so it cannot forge console-sink lines; Message keeps newlines (stack traces) and is redacted.
#endregion

namespace TimeWarp.Architecture.Features.BrowserLogs.Application;

using static TimeWarp.Architecture.Features.BrowserLogs.ForwardBrowserLogs;

public sealed partial class ForwardBrowserLogs
{
  public sealed partial class Handler : IRequestHandler<Command, OneOf<Response, SharedProblemDetails>>
  {
    private readonly IHostEnvironment HostEnvironment;
    private readonly BrowserLogRateLimiter BrowserLogRateLimiter;
    private readonly ILogger Logger;

    public Handler(IHostEnvironment hostEnvironment, BrowserLogRateLimiter browserLogRateLimiter, ILoggerFactory loggerFactory)
    {
      HostEnvironment = hostEnvironment;
      BrowserLogRateLimiter = browserLogRateLimiter;
      Logger = loggerFactory.CreateLogger(BrowserLogForwarding.CategoryName);
    }

    public ValueTask<OneOf<Response, SharedProblemDetails>> Handle(Command command, CancellationToken cancellationToken)
    {
      if (!BrowserLogForwarding.IsEnabled(HostEnvironment))
      {
        return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new SharedProblemDetails
        {
          Title = "Not found",
          Status = 404
        });
      }

      if (!BrowserLogRateLimiter.TryAcquire(command.Entries.Count))
      {
        return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new SharedProblemDetails
        {
          Title = "Too many requests",
          Status = 429,
          Detail = "Browser log forwarding rate limit exceeded."
        });
      }

      string pagePath = BrowserLogRedactor.Redact(command.PagePath ?? string.Empty)
        .Replace('\r', ' ')
        .Replace('\n', ' ');

      foreach (Entry entry in command.Entries)
      {
        LogLevel logLevel = ToLogLevel(entry.Level);

        if (Logger.IsEnabled(logLevel))
        {
          string message = BrowserLogRedactor.Redact(entry.Message);
          LogEntry(logLevel, entry.Source, pagePath, message);
        }
      }

      return ValueTask.FromResult<OneOf<Response, SharedProblemDetails>>(new Response { Accepted = command.Entries.Count });
    }

    private static LogLevel ToLogLevel(string level) => level switch
    {
      "error" => LogLevel.Error,
      "warn" => LogLevel.Warning,
      "debug" => LogLevel.Debug,
      _ => LogLevel.Information
    };

    [LoggerMessage(Message = "Browser {BrowserLogSource} {BrowserLogPagePath}: {BrowserLogMessage}")]
    private partial void LogEntry(LogLevel level, string browserLogSource, string browserLogPagePath, string browserLogMessage);
  }
}
