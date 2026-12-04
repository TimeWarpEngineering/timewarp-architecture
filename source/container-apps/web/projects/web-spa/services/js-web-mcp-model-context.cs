#region Purpose
// JS implementation of the WebMCP model context for the interactive circuit.
#endregion

#region Design
// Registered as this concrete type, not as IWebMcpModelContext, so a test can see that the
// template did not register the interface and can pass its own context to WebMcpRegistration.
// import() during prerender, or a disconnected circuit, is an absent API: registered 0.
// The module feature-detects document.modelContext, navigator.modelContext, and provideContext.
#endregion

namespace TimeWarp.Architecture.Services;

[SideEffectService]
public sealed class JsWebMcpModelContext : IWebMcpModelContext, IAsyncDisposable
{
  private readonly IJSRuntime JsRuntime;
  private readonly WebMcpDispatcher WebMcpDispatcher;
  private DotNetObjectReference<WebMcpDispatcher>? HostDotNetObjectReference;

  public JsWebMcpModelContext(IJSRuntime jsRuntime, WebMcpDispatcher webMcpDispatcher)
  {
    JsRuntime = jsRuntime;
    WebMcpDispatcher = webMcpDispatcher;
  }

  public async ValueTask<WebMcpApplyResult> ReplaceAsync
  (
    IReadOnlyList<WebMcpToolDescriptor> tools,
    CancellationToken cancellationToken
  )
  {
    ArgumentNullException.ThrowIfNull(tools);
    HostDotNetObjectReference ??= DotNetObjectReference.Create(WebMcpDispatcher);
    IJSObjectReference? moduleJSObjectReference = null;
    try
    {
      moduleJSObjectReference = await JsRuntime.InvokeAsync<IJSObjectReference>("import", cancellationToken, WebMcpJsModule.Specifier);
      return await moduleJSObjectReference.InvokeAsync<WebMcpApplyResult>
      (
        WebMcpJsModule.ReplaceExport,
        cancellationToken,
        HostDotNetObjectReference,
        tools
      );
    }
    catch (Exception exception) when
    (
      exception is JSException or JSDisconnectedException or InvalidOperationException
    )
    {
      return new WebMcpApplyResult(Available: false, Registered: 0);
    }
    finally
    {
      if (moduleJSObjectReference is not null)
      {
        try
        {
          await moduleJSObjectReference.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
      }
    }
  }

  public ValueTask DisposeAsync()
  {
    HostDotNetObjectReference?.Dispose();
    HostDotNetObjectReference = null;
    return ValueTask.CompletedTask;
  }
}
