#region Purpose
// TWA0022: SPA client code must dispatch through generated ActionSet methods, never a raw
// mediator Send.
#endregion

#region Design
// SPA-ness is supplied via a global analyzer config file (build_property.UsingMicrosoft-
// NETSdkBlazorWebAssembly) so tests do not depend on project SDK detection.
// Two cases pin the generated-code behaviour that diverges from every sibling TWA analyzer:
// a razor-generated tree MUST be analyzed (it carries user @code), while a TimeWarp.State
// ActionSet dispatcher tree — which calls Sender.Send and carries no GeneratedCodeAttribute —
// MUST be exempt.
// Given_Concrete_Receiver_Implementing_ISender_Flags: A concrete Mediator (or a state's Sender property typed as the implementation) must not slip past a check written only against the interface.
// Given_Generated_ActionSet_Dispatcher_Does_Not_Flag: TimeWarp.State's emitted dispatchers legitimately call Sender.Send and carry NO GeneratedCodeAttribute, so the path-based exemption is what saves them.
// Given_Unrelated_Send_Does_Not_Flag: Name-only matching would catch HttpClient/SignalR/hub sends; the receiver must be a mediator. Publish on the mediator itself is also out of scope.
// Given_Nameof_Mediator_Send_Does_Not_Flag: Neighbour of the MethodReference registration: nameof takes a method group but dispatches nothing. The downside is asymmetric here — warnings are errors repo-wide, so a false positive would break the build on an expression with no runtime behaviour at all.
// Given_Razor_Generated_Tree_Flags: a component's code block compiles into a razor.g.cs tree,
// which sibling analyzers skip. This analyzer still has to see it.
// Given_Method_Group_Reference_To_Send_Flags: a method-group conversion produces no invocation,
// so an invocation-only rule would let a Send wrapper be rebuilt.
#endregion

namespace TimeWarp.Architecture.Analyzers.Tests;

internal class Should_Ban_Direct_Mediator_Send_In_Spa
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Should_Ban_Direct_Mediator_Send_In_Spa>();

  private const string SpaGlobalConfig =
    """
    is_global = true
    build_property.UsingMicrosoftNETSdkBlazorWebAssembly = true
    """;

  private const string MediatorStubs =
    """
    #region Purpose
    // Minimal TimeWarp.Mediator stubs for TWA0022 tests.
    #endregion
    using System.Threading;
    using System.Threading.Tasks;

    namespace TimeWarp.Mediator
    {
      public interface IBaseRequest { }
      public interface IRequest : IBaseRequest { }
      public interface IRequest<out TResponse> : IBaseRequest { }

      public interface IPublisher
      {
        ValueTask Publish(object notification, CancellationToken cancellationToken = default);
      }

      public interface ISender
      {
        ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
        ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest;
        ValueTask<object> Send(object request, CancellationToken cancellationToken = default);
      }

      public interface ISender<TScope> : ISender { }

      public interface IMediator : ISender, IPublisher { }

      public class Mediator : IMediator
      {
        public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => default;
        public ValueTask Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => default;
        public ValueTask<object> Send(object request, CancellationToken cancellationToken = default) => default;
        public ValueTask Publish(object notification, CancellationToken cancellationToken = default) => default;
      }
    }
    """;

  private static CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> Test
  (
    string source,
    string sourcePath = "Feature.cs",
    string? globalConfig = SpaGlobalConfig
  )
  {
    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = new();
    if (globalConfig is not null)
    {
      csharpAnalyzerTest.TestState.AnalyzerConfigFiles.Add(("/.globalconfig", globalConfig));
    }

    csharpAnalyzerTest.TestState.Sources.Add(("Stubs.cs", MediatorStubs));
    csharpAnalyzerTest.TestState.Sources.Add((sourcePath, source));
    return csharpAnalyzerTest;
  }

  private static DiagnosticResult Flag(string path, int line, int startColumn, int endColumn, string receiver) =>
    new DiagnosticResult(id: "TWA0022", DiagnosticSeverity.Warning)
      .WithSpan(path, line, startColumn, line, endColumn)
      .WithArguments(receiver);

  public static async Task Given_Component_Sending_Via_Inherited_Mediator_Flags()
  {
    const string source =
      """
      #region Purpose
      // SPA component dispatching directly.
      #endregion
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public abstract class BaseComponent
      {
        protected IMediator Mediator { get; } = default!;
      }

      public class CounterPage : BaseComponent
      {
        public async Task Go(CancellationToken cancellationToken)
        {
          await Mediator.Send(new Ping(), cancellationToken);
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 19, 11, 55, "IMediator"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_NonComponent_Client_Service_Flags_Every_Send_Overload()
  {
    const string source =
      """
      #region Purpose
      // SPA hub wrapper dispatching directly (ChatHubConnection shape).
      #endregion
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }
      public class Query : IRequest<string> { }

      public class ChatHubConnection
      {
        private readonly ISender Sender;
        public ChatHubConnection(ISender sender) => Sender = sender;

        public async Task Go()
        {
          await Sender.Send(new Ping());
          await Sender.Send(new Query());
          await Sender.Send((object)new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 18, 11, 34, "ISender"));
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 19, 11, 35, "ISender"));
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 20, 11, 42, "ISender"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Concrete_Receiver_Implementing_ISender_Flags()
  {
    const string source =
      """
      #region Purpose
      // SPA code holding the concrete mediator.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public class ClientService
      {
        private readonly Mediator Concrete = new();

        public async Task Go()
        {
          await Concrete.Send(new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 15, 11, 36, "Mediator"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Razor_Generated_Tree_Flags()
  {
    const string source =
      """
      #region Purpose
      // Razor-generated tree carrying user-authored @code.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public class DesignSystemPage
      {
        protected IMediator Mediator { get; } = default!;

        private async Task TriggerException()
        {
          await Mediator.Send(new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest =
      Test(source, sourcePath: "Pages_DesignSystemPage_razor.g.cs");
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Pages_DesignSystemPage_razor.g.cs", 15, 11, 36, "IMediator"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Generated_ActionSet_Dispatcher_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // TimeWarp.State ActionSet dispatcher, as emitted.
      #endregion
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class ThrowExceptionAction : IRequest { }

      public class CounterState
      {
        protected ISender Sender { get; } = default!;

        public async Task ThrowException(CancellationToken cancellationToken)
        {
          await Sender.Send(new ThrowExceptionAction(), cancellationToken);
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest =
      Test(source, sourcePath: "App.CounterState.ThrowExceptionActionSet_Method.g.cs");
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_No_Blazor_WebAssembly_Property_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // Server-side handler.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public class ServerEndpoint
      {
        private readonly ISender Sender = default!;

        public async Task Go()
        {
          await Sender.Send(new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest =
      Test(source, globalConfig: null);
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Blazor_WebAssembly_Property_False_Does_Not_Flag()
  {
    const string globalConfig =
      """
      is_global = true
      build_property.UsingMicrosoftNETSdkBlazorWebAssembly = false
      """;

    const string source =
      """
      #region Purpose
      // Non-SPA project that still lists the property.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public class ServerEndpoint
      {
        private readonly ISender Sender = default!;

        public async Task Go()
        {
          await Sender.Send(new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest =
      Test(source, globalConfig: globalConfig);
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Unrelated_Send_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // SPA code sending through things that are not the mediator.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Transport
      {
        public Task Send(string message) => Task.CompletedTask;
      }

      public class ClientService
      {
        private readonly Transport Transport = new();
        private readonly IMediator Mediator = default!;

        public async Task Go()
        {
          await Transport.Send("hello");
          await Mediator.Publish(new object());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Nameof_Mediator_Send_Does_Not_Flag()
  {
    const string source =
      """
      #region Purpose
      // SPA code naming the method without calling it.
      #endregion
      using TimeWarp.Mediator;

      public class ClientService
      {
        private readonly IMediator Mediator = default!;

        public void Go()
        {
          _ = nameof(Mediator.Send);
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Method_Group_Reference_To_Send_Flags()
  {
    const string source =
      """
      #region Purpose
      // SPA code rebuilding the deleted Send wrapper via a method group.
      #endregion
      using System;
      using System.Threading;
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public class ClientService
      {
        private readonly IMediator Mediator = default!;

        public void Go()
        {
          Func<Ping, CancellationToken, ValueTask> dispatch = Mediator.Send;
          dispatch(new Ping(), default);
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 17, 57, 70, "IMediator"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Conditional_Access_Send_Flags()
  {
    const string source =
      """
      #region Purpose
      // SPA code dispatching through a null-conditional receiver.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public class ClientService
      {
        private readonly IMediator? Mediator;

        public void Go()
        {
          Mediator?.Send(new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 15, 14, 31, "IMediator"));
    await csharpAnalyzerTest.RunAsync();
  }

  public static async Task Given_Dispatch_Through_Public_State_Sender_Flags()
  {
    const string source =
      """
      #region Purpose
      // SPA code reaching the mediator through IState.Sender.
      #endregion
      using System.Threading.Tasks;
      using TimeWarp.Mediator;

      public class Ping : IRequest { }

      public interface IState { ISender Sender { get; } }
      public interface IStore { TState GetState<TState>() where TState : IState; }
      public class ChatState : IState { public ISender Sender => default!; }

      public class ClientService
      {
        private readonly IStore Store = default!;

        public async Task Go()
        {
          await Store.GetState<ChatState>().Sender.Send(new Ping());
        }
      }
      """;

    CSharpAnalyzerTest<SpaMediatorSendAnalyzer, RoslynTestVerifier> csharpAnalyzerTest = Test(source);
    csharpAnalyzerTest.ExpectedDiagnostics.Add(Flag("Feature.cs", 19, 11, 62, "ISender"));
    await csharpAnalyzerTest.RunAsync();
  }
}
