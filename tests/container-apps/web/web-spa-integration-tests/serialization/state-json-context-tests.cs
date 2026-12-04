#region Purpose
// Every web-spa TimeWarp.State state serializes through StateJsonContext, the type info State
// DevTools snapshots use (no Aspire host).
#endregion

#region Design
// TWS0013 makes the build list each state on StateJsonContext, but a listed state can still
// throw at serialize time (an unsupported property type, a converter the context cannot reach). This
// fact walks every concrete IState in the web-spa assembly, takes it from a real store (so Initialize
// has run), and serializes it with the context alone, no reflection fallback. A state the context does
// not list fails on GetTypeInfo. C-create AnalyticsSpaTestApplication: the store needs no live BFF.
#endregion

namespace StateJsonContext_;

using IAssemblyMarker = TimeWarp.Architecture.Attributes.IAssemblyMarker;

[TestTag("Integration")]
internal class Serialize_Should
{
  private static AnalyticsSpaTestApplication? AnalyticsSpaTestApplication;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Serialize_Should>();

  public static Task SetupOnce()
  {
    AnalyticsSpaTestApplication = new AnalyticsSpaTestApplication();
    return Task.CompletedTask;
  }

  public static Task CleanUpOnce()
  {
    AnalyticsSpaTestApplication?.Dispose();
    AnalyticsSpaTestApplication = null;
    return Task.CompletedTask;
  }

  public static Task Serialize_Every_State_Without_Reflection()
  {
    using SpaTestScope spaTestScope = SpaTestScope.Create(AnalyticsSpaTestApplication!);
    JsonSerializerOptions jsonSerializerOptions =
      new(JsonSerializerDefaults.Web) { TypeInfoResolver = StateJsonContext.Default };

    Type[] stateTypes =
      [..
        typeof(IAssemblyMarker).Assembly.GetTypes()
          .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(IState).IsAssignableFrom(type))
          .OrderBy(type => type.FullName, StringComparer.Ordinal)
      ];
    stateTypes.ShouldNotBeEmpty();

    foreach (Type stateType in stateTypes)
    {
      JsonTypeInfo jsonTypeInfo = jsonSerializerOptions.GetTypeInfo(stateType);
      IState state = spaTestScope.Store.GetState(stateType);

      string json = JsonSerializer.Serialize(state, jsonTypeInfo);

      json.ShouldStartWith("{", customMessage: stateType.FullName);
    }

    return Task.CompletedTask;
  }
}
