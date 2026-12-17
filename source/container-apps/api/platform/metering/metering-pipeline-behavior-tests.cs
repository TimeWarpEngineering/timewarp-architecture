#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/api/projects/api-contracts/api-contracts.csproj
#:project $(SourceDirectory)container-apps/api/projects/api-application/api-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// In-proc proof of the api-server metering seam: a listed operation is recorded once with its outcome, an unlisted one is not.
#endregion

#region Design
// One Api host (CreateApiAsync) with MeteringOptions:Operations = [weather-forecasts.list] and
// RecordingUsageMeter in place of the template's NoOpUsageMeter. Calls go through the mediator
// (Send), which is where MeteringPipelineBehavior runs; the HTTP endpoint dispatches through the
// same pipeline. A Days=-1 query fails FluentValidation, which runs inside the behavior, so it is
// recorded as not succeeded. GetAgentBearerIdentity has an [Operation] that is not listed, so the
// meter must not see it (with no agent caller its handler answers a 401 problem).
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Metering
{

  using System;
  using System.Collections.Concurrent;
  using System.Threading;
  using System.Threading.Tasks;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Configuration;
  using TimeWarp.Architecture.Features.AgentBearerSamples;
  using TimeWarp.Architecture.Features.WeatherForecasts;
  using TimeWarp.Architecture.Testing;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Integration")]
  internal class MeteringPipelineBehavior_Given_
  {
    private const string MeteredOperation = "weather-forecasts.list";

    private static HostGraph? HostGraph;
    private static readonly RecordingUsageMeter RecordingUsageMeter = new();

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<MeteringPipelineBehavior_Given_>();

    public static async Task SetupOnce()
    {
      HostGraph = await HostGraphFactory.CreateApiAsync(static serviceCollection =>
      {
        serviceCollection.RemoveAll<IUsageMeter>();
        serviceCollection.AddSingleton<IUsageMeter>(RecordingUsageMeter);
        serviceCollection.PostConfigure<MeteringOptions>(static meteringOptions => meteringOptions.Operations = [MeteredOperation]);
      });
    }

    public static async Task CleanUpOnce()
    {
      if (HostGraph is not null)
      {
        await HostGraph.DisposeAsync();
        HostGraph = null;
      }
    }

    public static async Task Listed_Operation_Is_Recorded_Once_As_Succeeded()
    {
      RecordingUsageMeter.MeteredCallConcurrentQueue.Clear();

      await HostGraph!.ApiTestServerApplication!.Send(new GetWeatherForecasts.Query { Days = 3 });

      MeteredCall meteredCall = RecordingUsageMeter.MeteredCallConcurrentQueue.ShouldHaveSingleItem();
      meteredCall.OperationName.ShouldBe(MeteredOperation);
      meteredCall.RequestTypeName.ShouldBe(nameof(GetWeatherForecasts.Query));
      meteredCall.Succeeded.ShouldBeTrue();
      meteredCall.Elapsed.ShouldBeGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    public static async Task Validation_Failure_Is_Recorded_As_Not_Succeeded()
    {
      RecordingUsageMeter.MeteredCallConcurrentQueue.Clear();

      await HostGraph!.ApiTestServerApplication!.Send(new GetWeatherForecasts.Query { Days = -1 });

      MeteredCall meteredCall = RecordingUsageMeter.MeteredCallConcurrentQueue.ShouldHaveSingleItem();
      meteredCall.OperationName.ShouldBe(MeteredOperation);
      meteredCall.Succeeded.ShouldBeFalse();
    }

    public static async Task Unlisted_Operation_Is_Not_Recorded()
    {
      RecordingUsageMeter.MeteredCallConcurrentQueue.Clear();

      await HostGraph!.ApiTestServerApplication!.Send(new GetAgentBearerIdentity.Query());

      RecordingUsageMeter.MeteredCallConcurrentQueue.ShouldBeEmpty();
    }
  }

  internal sealed class RecordingUsageMeter : IUsageMeter
  {
    public ConcurrentQueue<MeteredCall> MeteredCallConcurrentQueue { get; } = new();

    public ValueTask RecordAsync(MeteredCall meteredCall, CancellationToken cancellationToken)
    {
      MeteredCallConcurrentQueue.Enqueue(meteredCall);
      return ValueTask.CompletedTask;
    }
  }

}
