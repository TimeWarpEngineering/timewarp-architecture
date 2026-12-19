#region Purpose
// Exercise Ramani's runtime profile checks for the ledger model.
#endregion

namespace LedgerModelDefinition_;

internal class Definition_Given_LedgerModel
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Definition_Given_LedgerModel>();

  public static Task Ledger_Should_BuildWithNoDiagnostic()
  {
    global::TimeWarp.Ramani.Classes.ClassModelDefinition classModelDefinition = TimeWarp.Architecture.Payment.LedgerModel.Definition();

    classModelDefinition.Diagnostics.ShouldBeEmpty();
    classModelDefinition.Classes.Select(static modelClass => modelClass.Name)
      .ShouldBe(["CreditBalance", "CreditDebit", "CreditReceipt", "ConsumedPaymentReference"], ignoreOrder: true);
    return Task.CompletedTask;
  }
}
