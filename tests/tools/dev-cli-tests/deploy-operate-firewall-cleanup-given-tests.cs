#region Purpose
// Gates the firewall-rule cleanup on failure.
#endregion

namespace DeployOperate_;

internal class FirewallCleanup_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<FirewallCleanup_Given_>();

  private static readonly ProcessStep CreateProcessStep = new("az", ["create"]);
  private static readonly ProcessStep BundleProcessStep = new("bundle", ["--connection", "x"], Capture: true);
  private static readonly ProcessStep DeleteProcessStep = new("az", ["delete"]);
  private static readonly Action<string> NoReport = _ => { };

  private static Func<ProcessStep, CancellationToken, Task<int>> Runner(List<string> log, Func<ProcessStep, int> exitCode) =>
    (processStep, _) =>
    {
      log.Add(processStep.Arguments[0]);
      return Task.FromResult(exitCode(processStep));
    };

  public static async Task Success_Should_CreateRunAndDelete()
  {
    List<string> log = [];
    AcaMigrationResult acaMigrationResult = await DeployAca.RunAcaBundleAsync(CreateProcessStep, BundleProcessStep, DeleteProcessStep, Runner(log, _ => 0), NoReport, CancellationToken.None);
    log.ShouldBe(["create", "--connection", "delete"]);
    acaMigrationResult.ShouldBe(new AcaMigrationResult(0, 0, null));
  }

  public static async Task FailedBundle_Should_StillDeleteTheRuleAndReportTheBundlesExitCode()
  {
    List<string> log = [];
    AcaMigrationResult acaMigrationResult = await DeployAca.RunAcaBundleAsync(
      CreateProcessStep, BundleProcessStep, DeleteProcessStep, Runner(log, processStep => processStep == BundleProcessStep ? 3 : 0), NoReport, CancellationToken.None);
    log.ShouldBe(["create", "--connection", "delete"]);
    acaMigrationResult.ExitCode.ShouldBe(3);
    acaMigrationResult.CleanupFailure.ShouldBeNull();
  }

  public static async Task FailedCreate_Should_SkipTheBundleAndStillDelete()
  {
    List<string> log = [];
    AcaMigrationResult acaMigrationResult = await DeployAca.RunAcaBundleAsync(
      CreateProcessStep, BundleProcessStep, DeleteProcessStep, Runner(log, processStep => processStep == CreateProcessStep ? 2 : 0), NoReport, CancellationToken.None);
    log.ShouldBe(["create", "delete"]);
    acaMigrationResult.ExitCode.ShouldBe(2);
  }

  public static async Task ThrowingBundle_Should_StillDeleteTheRule()
  {
    List<string> log = [];
    Task<int> Run(ProcessStep processStep, CancellationToken _)
    {
      log.Add(processStep.Arguments[0]);
      return processStep == BundleProcessStep ? throw new OperationCanceledException("Ctrl+C") : Task.FromResult(0);
    }

    await Should.ThrowAsync<OperationCanceledException>(() => DeployAca.RunAcaBundleAsync(CreateProcessStep, BundleProcessStep, DeleteProcessStep, Run, NoReport, CancellationToken.None));
    log.ShouldBe(["create", "--connection", "delete"]);
  }

  public static async Task CancelledToken_Should_NotCancelTheDelete()
  {
    using CancellationTokenSource cancelledCancellationTokenSource = new();
    await cancelledCancellationTokenSource.CancelAsync();
    CancellationToken deleteCancellationToken = default;
    Task<int> Run(ProcessStep processStep, CancellationToken cancellationToken)
    {
      if (processStep == DeleteProcessStep)
      {
        deleteCancellationToken = cancellationToken;
      }

      return Task.FromResult(processStep == BundleProcessStep ? 130 : 0);
    }

    await DeployAca.RunAcaBundleAsync(CreateProcessStep, BundleProcessStep, DeleteProcessStep, Run, NoReport, cancelledCancellationTokenSource.Token);
    deleteCancellationToken.IsCancellationRequested.ShouldBeFalse();
  }

  public static async Task FailedDelete_Should_FailTheRunAndPrintTheCommand()
  {
    List<string> log = [];
    AcaMigrationResult acaMigrationResult = await DeployAca.RunAcaBundleAsync(
      CreateProcessStep, BundleProcessStep, DeleteProcessStep, Runner(log, processStep => processStep == DeleteProcessStep ? 1 : 0), NoReport, CancellationToken.None);
    acaMigrationResult.ExitCode.ShouldBe(1);
    acaMigrationResult.CleanupExitCode.ShouldBe(1);
    acaMigrationResult.CleanupFailure.ShouldBe("exit 1");

    string message = DeployAca.FirewallCleanupFailedMessage("rg", "pg1", "sub", "exit 1");
    message.ShouldContain("could NOT be deleted");
    message.ShouldContain("az postgres flexible-server firewall-rule delete --resource-group rg --name pg1 --subscription sub --rule-name operator-migrate --yes");
  }

  public static async Task ThrowingBundleAndFailedDelete_Should_StillReportTheCleanupFailure()
  {
    List<string> reported = [];
    static Task<int> Run(ProcessStep processStep, CancellationToken _)
    {
      return processStep == BundleProcessStep ? throw new OperationCanceledException("Ctrl+C") : Task.FromResult(processStep == DeleteProcessStep ? 1 : 0);
    }

    await Should.ThrowAsync<OperationCanceledException>(
      () => DeployAca.RunAcaBundleAsync(CreateProcessStep, BundleProcessStep, DeleteProcessStep, Run, reported.Add, CancellationToken.None));
    reported.ShouldBe(["exit 1"]);
  }

  public static async Task ThrowingDelete_Should_BeReportedNotSwallowed()
  {
    static Task<int> Run(ProcessStep processStep, CancellationToken _)
    {
      return processStep == DeleteProcessStep ? throw new InvalidOperationException("az vanished") : Task.FromResult(0);
    }

    AcaMigrationResult acaMigrationResult = await DeployAca.RunAcaBundleAsync(CreateProcessStep, BundleProcessStep, DeleteProcessStep, Run, NoReport, CancellationToken.None);
    acaMigrationResult.ExitCode.ShouldBe(1);
    acaMigrationResult.CleanupFailure.ShouldBe("az vanished");
  }
}
