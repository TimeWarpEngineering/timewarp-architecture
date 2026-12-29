#region Purpose
// Exercise document strings, interpolated markup, response assignments and result content types.
#endregion

namespace TimeWarp.Architecture.Analyzers.Tests;

internal class Server_Html_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Server_Html_Given_>();

  public static async Task Server_Rejects_Documents_And_Html_Responses()
  {
    CSharpAnalyzerTest<ServerHtmlAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = new()
    {
      ReferenceAssemblies = ReferenceAssemblies.Net.Net80
    };
    csharpAnalyzerTest.TestState.Sources.Add(("web-server/Endpoint.cs", """
      class Results
      {
        string ContentType { get; set; }
        void Content(string contentType) { }
        void Run(string name)
        {
          const string html = "text/html; charset=utf-8";
          Content({|TWA0059:html|});
          {|TWA0059:ContentType = "TEXT/HTML"|};
          string document = {|TWA0059:"<!DOCTYPE html>"|};
          string page = $"{|TWA0059:<html lang='en'>|}{name}</html>";
          Content("application/json");
          Catalog.Target("text/html");
          string fragment = "<p>message</p>";
        }
      }
      static class Catalog { public static void Target(string mediaType) { } }
      """));
    await csharpAnalyzerTest.RunAsync();
  }
}
