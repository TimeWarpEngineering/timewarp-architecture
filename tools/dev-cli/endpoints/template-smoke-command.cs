#region Purpose
// Pack, install, generate, and build the template to catch sourceName/package dual-mode regressions.
#endregion
#region Design
// Thin Nuru route: options plus a Handler that delegates to TemplateSmokeRunner (services/template-smoke/).
// The variant matrix lives in TemplateSmokeMatrix, pack/install in TemplateSmokePackaging, and shared
// asserts in the types TemplateSmokeHarness composes; each carries the rationale for the behavior it owns.
#endregion

namespace DevCli.Commands;

[NuruRoute("template-smoke", Description = "Pack and smoke-test SmokeDefault, then build SmokeNoPostgres")]
internal sealed class TemplateSmokeCommand : ICommand<Unit>
{
  [Option("matrix", "m", Description = "Run full smoke for all variants (defaults, each flag off, api-and-grpc off, web-only)")]
  public bool Matrix { get; set; }

  [Option("variant", Description = "Smoke only this SmokeMatrix variant by name (for example SmokeWebOnly)")]
  public string? Variant { get; set; }

  [Option("app-tests", Description = "Also run each generated app's test projects (aspire, integration, Playwright; needs Docker)")]
  public bool AppTests { get; set; }

  internal sealed class Handler : IRequestHandler<TemplateSmokeCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(TemplateSmokeCommand command, CancellationToken ct)
    {
      await new TemplateSmokeRunner(Terminal).RunAsync(command.Matrix, command.Variant, command.AppTests, ct);
      return Unit.Value;
    }
  }
}
