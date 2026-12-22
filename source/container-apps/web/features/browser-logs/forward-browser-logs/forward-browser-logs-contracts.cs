#region Purpose
// Endpoint-centric contract for forwarding browser console output to the web-server log pipeline.
#endregion

#region Design
// Development/Testing diagnostics: a JS hook loaded by the host page batches console errors/warnings,
// window errors and unhandled rejections and POSTs them here so they surface in the Aspire
// dashboard structured logs (category Web.Spa.Browser). JS is required (not a WASM ILoggerProvider)
// because boot failures such as a Mono assembly-load assertion happen before the .NET runtime starts.
// [EndpointAllowAnonymous]: runtime failures occur before sign-in. Outside Development and Testing
// the handler returns 404 (fail-closed), and it is rate limited, so the anonymous surface is dev-only.
// Nullability agrees with the validator (TWA0002/0003): Entries/Level/Source/Message are required
// (non-null, NotEmpty); PagePath is optional (null allowed, max length only).
// Levels/Sources are plain strings so the JS hook needs no enum wire format.
// Entries uses a stop cascade so a null list fails as 400, never an NRE that would be a 500 in the count rule.
// Production posture: the generated endpoint stays mapped (the generator has no environment gate),
// so binding + validation run before the handler's 404. Accepted: the 400 shape exposes only this
// public template contract, the 404 body is generic, and validation is bounded by the stop cascade.
#endregion

namespace TimeWarp.Architecture.Features.BrowserLogs;

[ApiEndpoint]
[EndpointAllowAnonymous("Boot and runtime failures occur before sign-in; the handler is fail-closed (404) outside Development/Testing and rate limited.")]
public static partial class ForwardBrowserLogs
{
  public const int MaxEntriesPerBatch = 50;
  public const int MaxMessageLength = 4096;
  public const int MaxPagePathLength = 512;

  public static readonly IReadOnlyList<string> AllowedLevels = ["error", "warn", "info", "log", "debug"];
  public static readonly IReadOnlyList<string> AllowedSources = ["console", "window.error", "unhandledrejection"];

  [ApiRoute(RouteTemplate: "api/browser-logs", HttpVerb.Post)]
  [Operation("browser-logs.forward", Description = "Forward browser console entries to the server log pipeline.", Group = "browser-logs")]
  public sealed partial class Command : IApiRequest, ICommand<OneOf<Response, SharedProblemDetails>>
  {
    [Description("Console entries to forward.")]
    public List<Entry> Entries { get; set; } = [];
    [Description("Path of the page that produced the entries.")]
    public string? PagePath { get; set; }
  }

  public sealed class Entry
  {
    [Description("One of AllowedLevels.")]
    public string Level { get; set; } = null!;

    [Description("One of AllowedSources.")]
    public string Source { get; set; } = null!;

    [Description("The log message.")]
    public string Message { get; set; } = null!;
  }

  public sealed class Validator : AbstractValidator<Command>
  {
    public Validator()
    {
      RuleFor(command => command.Entries)
        .Cascade(CascadeMode.Stop)
        .NotEmpty()
        .Must(entries => entries.Count <= MaxEntriesPerBatch)
        .WithMessage($"A batch carries at most {MaxEntriesPerBatch} entries.");

      RuleForEach(command => command.Entries)
        .NotNull()
        .ChildRules(entryInlineValidator =>
        {
          entryInlineValidator.RuleFor(entry => entry.Level).NotEmpty().Must(level => AllowedLevels.Contains(level));
          entryInlineValidator.RuleFor(entry => entry.Source).NotEmpty().Must(source => AllowedSources.Contains(source));
          entryInlineValidator.RuleFor(entry => entry.Message).NotEmpty().MaximumLength(MaxMessageLength);
        });

      RuleFor(command => command.PagePath)
        .MaximumLength(MaxPagePathLength);
    }
  }

  public sealed class Response : BaseResponse
  {
    [Description("Number of entries accepted.")]
    public int Accepted { get; init; }
  }
}
