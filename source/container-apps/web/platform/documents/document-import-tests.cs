#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Proves CSV neutralization keeps numeric text and that a preview token rejects a different actor.
#endregion

#region Design
// +66 is a Thai calling code and must survive a CSV round trip. A formula prefix must not.
// The token key is 32 zero bytes. The class is internal so the Jaribu underscores are not public identifiers.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Documents
{
using Shouldly;
using static TimeWarp.Jaribu.TestRunner;

internal class CsvFormula_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CsvFormula_Given_>();

  public static Task PhoneAndFormula_Should_RoundTrip()
  {
    CsvFormula.Neutralize("+66 81").ShouldBe("'+66 81");
    CsvFormula.Neutralize("+6681").ShouldBe("+6681");
    CsvFormula.Neutralize("-12.5").ShouldBe("-12.5");
    CsvFormula.Neutralize("=cmd").ShouldBe("'=cmd");
    CsvFormula.Restore(CsvFormula.Neutralize("+6681")).ShouldBe("+6681");
    CsvFormula.Restore(CsvFormula.Neutralize("=cmd")).ShouldBe("=cmd");
    CsvFormula.Restore(CsvFormula.Neutralize("+66 81")).ShouldBe("+66 81");
    return Task.CompletedTask;
  }
}

internal class ImportPreviewToken_Given_
{
  private static readonly byte[] Key = new byte[32];

  private static readonly DateTimeOffset ExpiresAt = new(2027, 1, 2, 0, 0, 0, TimeSpan.Zero);

  private const string Digest = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ImportPreviewToken_Given_>();

  public static Task MatchingApply_Should_AcceptUntilExpiryOrActorChanges()
  {
    string token = ImportPreviewToken.Issue(Key, "principal", Digest, "map-1", ExpiresAt);
    DateTimeOffset during = ExpiresAt.AddMinutes(-1);
    ImportPreviewToken.TryAccept(Key, token, "principal", Digest, "map-1", during).ShouldBeTrue();
    ImportPreviewToken.TryAccept(Key, token, "other", Digest, "map-1", during).ShouldBeFalse();
    ImportPreviewToken.TryAccept(Key, token, "principal", Digest, "map-2", during).ShouldBeFalse();
    ImportPreviewToken.TryAccept(Key, token, "principal", Digest, "map-1", ExpiresAt).ShouldBeFalse();
    return Task.CompletedTask;
  }
}
}
