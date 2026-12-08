#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:package TimeWarp.Ramani.UseCases
#:package TimeWarp.Amuru
#:package TimeWarp.Amuru.Tools
#:include global-usings.cs
#:include ../architecture-start-tests/architecture-start-use-cases.cs
#:include architecture-start-sandbox-support-tests.cs
#:include ../../../tools/dev-cli/services/git-new-repo.cs
#:property PublishAot=false

#region Purpose
// Jaribu runfile for the clean-sandbox architecture-start scenarios.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace ArchitectureStartSandbox_
{
  internal class Run_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => TimeWarp.Jaribu.TestRunner.RegisterTests<Run_Given_>();

    [Timeout(7200000)]
    public static async Task CleanDirectory_Should_RunEveryScenario()
    {
      using TimeWarp.Amuru.ScriptContext scriptContext = TimeWarp.Amuru.ScriptContext.FromEntryPoint(changeToScriptDirectory: false);
      string? root = scriptContext.ScriptDirectory;
      while (root is not null && !File.Exists(Path.Combine(root, "timewarp-architecture.slnx")))
      {
        root = Path.GetDirectoryName(root);
      }

      root.ShouldNotBeNull();
      IReadOnlyList<string> failures = await ArchitectureStartSandbox.RunAsync(root);
      failures.ShouldBeEmpty();
    }
  }
}
