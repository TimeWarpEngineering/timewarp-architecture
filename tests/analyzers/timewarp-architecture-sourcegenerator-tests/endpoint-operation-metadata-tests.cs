#region Purpose
// Endpoint emit metadata stores [Operation] name, description, group, title, and tool hints.
#endregion

namespace TimeWarp.Architecture.SourceGenerator.Tests;

internal class EndpointOperationMetadata_Tests
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<EndpointOperationMetadata_Tests>();

  public static Task Should_Carry_Operation_Name_And_Description()
  {
    const string source = """
      namespace TimeWarp.Contracts
      {
          [System.AttributeUsage(System.AttributeTargets.Class)]
          public sealed class OperationAttribute : System.Attribute
          {
              public OperationAttribute(string name) { Name = name; }
              public string Name { get; }
              public string? Description { get; set; }
          }
      }

      namespace TimeWarp.Foundation.Features
      {
          public enum HttpVerb { Get }
          public sealed class ApiRouteAttribute : System.Attribute
          {
              public ApiRouteAttribute(string route, HttpVerb verb) { }
          }
      }

      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("roles.get", Description = "Get one role.")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }

              public sealed class Response { }
          }
      }
      """;

    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      "OperationMetadata",
      [CSharpSyntaxTree.ParseText(source)],
      [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    INamedTypeSymbol? outerNamedTypeSymbol = csharpCompilation.GetTypeByMetadataName("Test.Features.Admin.Roles.GetRole");
    outerNamedTypeSymbol.ShouldNotBeNull();

    EndpointEmitModel endpointEmitModel = EndpointEmitModel.FromSymbol(outerNamedTypeSymbol);
    endpointEmitModel.OperationName.ShouldBe("roles.get");
    endpointEmitModel.OperationDescription.ShouldBe("Get one role.");
    endpointEmitModel.OperationGroup.ShouldBeNull();
    endpointEmitModel.RequestTypeName.ShouldBe("Query");
    return Task.CompletedTask;
  }

  public static Task Should_Leave_Operation_Empty_When_The_Request_Has_None()
  {
    const string source = """
      namespace TimeWarp.Foundation.Features
      {
          public enum HttpVerb { Get }
          public sealed class ApiRouteAttribute : System.Attribute
          {
              public ApiRouteAttribute(string route, HttpVerb verb) { }
          }
      }

      namespace Test.Features.WeatherForecast
      {
          public static class GetWeatherForecasts
          {
              [TimeWarp.Foundation.Features.ApiRoute("api/weatherForecasts", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }
          }
      }
      """;

    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      "OperationMetadataAbsent",
      [CSharpSyntaxTree.ParseText(source)],
      [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    INamedTypeSymbol outerNamedTypeSymbol = csharpCompilation.GetTypeByMetadataName("Test.Features.WeatherForecast.GetWeatherForecasts")!;
    EndpointEmitModel endpointEmitModel = EndpointEmitModel.FromSymbol(outerNamedTypeSymbol);
    endpointEmitModel.OperationName.ShouldBeNull();
    endpointEmitModel.OperationDescription.ShouldBeNull();
    endpointEmitModel.OperationGroup.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Should_Read_The_Real_OperationAttribute()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("roles.get", Description = "Get one role.")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataReal");
    endpointEmitModel.OperationName.ShouldBe("roles.get");
    endpointEmitModel.OperationDescription.ShouldBe("Get one role.");
    endpointEmitModel.OperationGroup.ShouldBeNull();
    endpointEmitModel.OperationTitle.ShouldBeNull();
    endpointEmitModel.OperationDestructive.ShouldBeNull();
    endpointEmitModel.OperationOpenWorld.ShouldBeNull();
    endpointEmitModel.Route.ShouldBe("api/Roles/{RoleId}");
    return Task.CompletedTask;
  }

  public static Task Should_Drop_A_Whitespace_Operation_Name()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation(" ", Description = "Get one role.")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataBlankName");
    endpointEmitModel.OperationName.ShouldBeNull();
    endpointEmitModel.OperationDescription.ShouldBeNull();
    endpointEmitModel.OperationGroup.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Should_Drop_A_Whitespace_Operation_Description()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("roles.get", Description = "  ")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataBlankDescription");
    endpointEmitModel.OperationName.ShouldBe("roles.get");
    endpointEmitModel.OperationDescription.ShouldBeNull();
    endpointEmitModel.OperationGroup.ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task Should_Carry_Operation_Group_Without_Changing_The_Route()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("get_symbol", Description = "Resolve one symbol.", Group = "symbols")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataGroup");
    endpointEmitModel.OperationName.ShouldBe("get_symbol");
    endpointEmitModel.OperationDescription.ShouldBe("Resolve one symbol.");
    endpointEmitModel.OperationGroup.ShouldBe("symbols");
    endpointEmitModel.Route.ShouldBe("api/Roles/{RoleId}");
    return Task.CompletedTask;
  }

  public static Task Should_Keep_Dotted_And_Spaced_Operation_Groups()
  {
    const string dotted = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("rename_symbol", Group = "edit.symbol")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }
          }
      }
      """;

    const string spaced = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("rename_parameter", Group = "edit symbol")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }
          }
      }
      """;

    EndpointEmitModel dottedEndpointEmitModel = ModelFrom(dotted, "OperationMetadataDottedGroup");
    EndpointEmitModel spacedEndpointEmitModel = ModelFrom(spaced, "OperationMetadataSpacedGroup");
    dottedEndpointEmitModel.OperationName.ShouldBe("rename_symbol");
    dottedEndpointEmitModel.OperationGroup.ShouldBe("edit.symbol");
    dottedEndpointEmitModel.Route.ShouldBe("api/Roles");
    spacedEndpointEmitModel.OperationName.ShouldBe("rename_parameter");
    spacedEndpointEmitModel.OperationGroup.ShouldBe("edit symbol");
    spacedEndpointEmitModel.Route.ShouldBe("api/Roles");
    return Task.CompletedTask;
  }

  public static Task Should_Drop_A_Whitespace_Operation_Group()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("roles.get", Description = "Get one role.", Group = "  ")]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Get)]
              public sealed class Query { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataBlankGroup");
    endpointEmitModel.OperationName.ShouldBe("roles.get");
    endpointEmitModel.OperationDescription.ShouldBe("Get one role.");
    endpointEmitModel.OperationGroup.ShouldBeNull();
    endpointEmitModel.Route.ShouldBe("api/Roles/{RoleId}");
    return Task.CompletedTask;
  }

  public static Task Should_Carry_Title_And_Tool_Hints_Without_Changing_The_Route()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("notes.append", Description = "Append a note to the log.", Title = "Append note")]
              [TimeWarp.Contracts.Destructive(false)]
              [TimeWarp.Contracts.OpenWorld(false)]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Post)]
              public sealed class Command { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataHints");
    endpointEmitModel.OperationName.ShouldBe("notes.append");
    endpointEmitModel.OperationDescription.ShouldBe("Append a note to the log.");
    endpointEmitModel.OperationTitle.ShouldBe("Append note");
    endpointEmitModel.OperationDestructive.ShouldBe(false);
    endpointEmitModel.OperationOpenWorld.ShouldBe(false);
    endpointEmitModel.Route.ShouldBe("api/Roles/{RoleId}");
    return Task.CompletedTask;
  }

  public static Task Should_Treat_A_Bare_Hint_Attribute_As_True()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("purge_cache", Title = "  ")]
              [TimeWarp.Contracts.Destructive]
              [TimeWarp.Contracts.OpenWorld]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles", TimeWarp.Foundation.Features.HttpVerb.Delete)]
              public sealed class Command { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataBareHints");
    endpointEmitModel.OperationName.ShouldBe("purge_cache");
    endpointEmitModel.OperationTitle.ShouldBeNull();
    endpointEmitModel.OperationDestructive.ShouldBe(true);
    endpointEmitModel.OperationOpenWorld.ShouldBe(true);
    endpointEmitModel.Route.ShouldBe("api/Roles");
    return Task.CompletedTask;
  }

  public static Task Should_Drop_Hints_When_The_Operation_Name_Is_Whitespace()
  {
    const string source = """
      namespace Test.Features.Admin.Roles
      {
          public static class GetRole
          {
              [TimeWarp.Contracts.Operation("  ", Description = "Purge the cache.", Title = "Purge cache")]
              [TimeWarp.Contracts.Destructive]
              [TimeWarp.Contracts.OpenWorld]
              [TimeWarp.Foundation.Features.ApiRoute("api/Roles/{RoleId}", TimeWarp.Foundation.Features.HttpVerb.Delete)]
              public sealed class Command { }

              public sealed class Response { }
          }
      }
      """;

    EndpointEmitModel endpointEmitModel = ModelFrom(source, "OperationMetadataBlankNameHints");
    endpointEmitModel.OperationName.ShouldBeNull();
    endpointEmitModel.OperationDescription.ShouldBeNull();
    endpointEmitModel.OperationGroup.ShouldBeNull();
    endpointEmitModel.OperationTitle.ShouldBeNull();
    endpointEmitModel.OperationDestructive.ShouldBeNull();
    endpointEmitModel.OperationOpenWorld.ShouldBeNull();
    endpointEmitModel.Route.ShouldBe("api/Roles/{RoleId}");
    return Task.CompletedTask;
  }

  private static EndpointEmitModel ModelFrom(string requestSource, string assemblyName)
  {
    const string stubs = """
      namespace TimeWarp.Foundation.Features
      {
          public enum HttpVerb { Get, Post, Delete }
          public sealed class ApiRouteAttribute : System.Attribute
          {
              public ApiRouteAttribute(string route, HttpVerb verb) { }
          }
      }
      """;

    string runtime = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
      .Split(Path.PathSeparator)
      .First(static path => Path.GetFileName(path).Equals("System.Runtime.dll", StringComparison.OrdinalIgnoreCase));
    CSharpCompilation csharpCompilation = CSharpCompilation.Create(
      assemblyName,
      [CSharpSyntaxTree.ParseText(stubs), CSharpSyntaxTree.ParseText(requestSource)],
      [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(runtime),
        MetadataReference.CreateFromFile(typeof(TimeWarp.Contracts.OperationAttribute).Assembly.Location)
      ],
      new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    ImmutableArray<Diagnostic> errors =
    [
      .. csharpCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
    ];
    errors.ShouldBeEmpty(string.Join(Environment.NewLine, errors.Select(static diagnostic => diagnostic.ToString())));

    INamedTypeSymbol outerNamedTypeSymbol = csharpCompilation.GetTypeByMetadataName("Test.Features.Admin.Roles.GetRole")!;
    outerNamedTypeSymbol.GetTypeMembers().Single(static memberNamedTypeSymbol => memberNamedTypeSymbol.Name is "Query" or "Command").GetAttributes()
      .Any(static attributeData =>
        attributeData.AttributeClass is { TypeKind: not TypeKind.Error } namedTypeSymbol
        && namedTypeSymbol.ToDisplayString() == "TimeWarp.Contracts.OperationAttribute")
      .ShouldBeTrue();
    return EndpointEmitModel.FromSymbol(outerNamedTypeSymbol);
  }
}
