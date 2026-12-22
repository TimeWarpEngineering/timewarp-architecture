#region Purpose
// Fails when a shipped analyzer suppression has no inventory record, or a record no longer matches a suppression.
#endregion

#region Design
// Same scan dev build runs before MSBuild. The pure review lives in services/analyzer-exception-inventory.cs.
#endregion

namespace DevCli.Commands;

[NuruRoute("check-analyzer-exceptions", Description = "Fail when a shipped analyzer suppression is not in the inventory")]
internal sealed class CheckAnalyzerExceptionsCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<CheckAnalyzerExceptionsCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(CheckAnalyzerExceptionsCommand command, CancellationToken cancellationToken)
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      await AnalyzerExceptionInventory.ReportAsync(
        root,
        message => Terminal.WriteLine(message),
        message => Terminal.WriteErrorLine(message.Red()),
        cancellationToken);
      return Unit.Value;
    }
  }
}
