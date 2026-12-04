#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:project $(TestsDirectory)common/timewarp-testing/timewarp-testing.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property DefineConstants=$(DefineConstants);api

#region Purpose
// Proves the dictation relay refuses an anonymous caller, a bad sample rate, a missing key, and
// the rate cap; relays audio and streams the transcript; reports a stalled finalize as timed-out,
// an empty transcript as no-speech, and an upstream error as failed; ends quietly when the browser
// leaves; and stops relaying past the length cap. Proves the xAI stream URI, the event reading,
// and the transcript built from the event order xAI was seen to send on 2026-11-24.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{
  using System.Text.Json;
  using System.Threading.Channels;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.AgentChats.TranscribeAgentAudio;

  [TestTag("Unit")]
  internal class DictationRelayGiven
  {
    private const int Rate = 16000;

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<DictationRelayGiven>();

    public static async Task RefusesAnAnonymousCaller()
    {
      await using ScriptedSpeech scriptedSpeech = new();
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new();

      await new DictationRelay(new FixedPrincipal(null), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Error(ErrorCodes.Unauthenticated)]);
      scriptedSpeech.Opens.ShouldBe(0);
    }

    public static async Task RefusesAnUnsupportedSampleRate()
    {
      await using ScriptedSpeech scriptedSpeech = new();
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new();

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, 12345, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Error(ErrorCodes.BadRequest)]);
      scriptedSpeech.Opens.ShouldBe(0);
    }

    public static async Task RefusesAMissingKeyWithoutDialing()
    {
      await using ScriptedSpeech scriptedSpeech = new() { Configured = false };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new();

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Error(ErrorCodes.NeedsKey)]);
      scriptedSpeech.Opens.ShouldBe(0);
    }

    public static async Task RefusesWhenTheCapIsFull()
    {
      await using ScriptedSpeech scriptedSpeech = new();
      using AgentChatAdmission agentChatAdmission = new();
      using AgentChatAdmission.AdmissionLease firstAdmissionLease = await agentChatAdmission.TryAdmitAsync(FixedPrincipal.Key, CancellationToken.None);
      using AgentChatAdmission.AdmissionLease secondAdmissionLease = await agentChatAdmission.TryAdmitAsync(FixedPrincipal.Key, CancellationToken.None);
      ScriptedChannel scriptedChannel = new();

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Error(ErrorCodes.Busy)]);
      scriptedSpeech.Opens.ShouldBe(0);
    }

    public static async Task RelaysAudioAndStreamsTheTranscript()
    {
      await using ScriptedSpeech scriptedSpeech = new()
      {
        OnAudio = [new SpeechEvent(SpeechEventKind.Interim, "Hel"), new SpeechEvent(SpeechEventKind.ChunkFinal, "Hello")],
        OnComplete = [new SpeechEvent(SpeechEventKind.UtteranceFinal, "Hello there."), new SpeechEvent(SpeechEventKind.Done, "")]
      };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new(Audio(4), Audio(6), Done());

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe(
      [
        DictationMessages.Ready,
        DictationMessages.Partial("Hel"),
        DictationMessages.Partial("Hello"),
        DictationMessages.Partial("Hello there."),
        DictationMessages.Done("Hello there.")
      ]);
      scriptedSpeech.AudioBytes.ShouldBe(10);
      scriptedSpeech.Completes.ShouldBe(1);
      scriptedSpeech.Disposed.ShouldBeTrue();
    }

    public static async Task ReportsAStalledFinalizeAsTimedOut()
    {
      await using ScriptedSpeech scriptedSpeech = new();
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new(Audio(4), Done());
      DictationRelay dictationRelay = new(new FixedPrincipal(), scriptedSpeech, agentChatAdmission) { FinalizeTimeout = TimeSpan.FromMilliseconds(100) };

      await dictationRelay.RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent[^1].ShouldBe(DictationMessages.Error(ErrorCodes.TimedOut));
      scriptedSpeech.Completes.ShouldBe(1);
    }

    public static async Task ReportsAnEmptyTranscriptAsNoSpeech()
    {
      await using ScriptedSpeech scriptedSpeech = new() { OnComplete = [new SpeechEvent(SpeechEventKind.Done, "")] };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new(Audio(4), Done());

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Ready, DictationMessages.Error(ErrorCodes.NoSpeech)]);
    }

    public static async Task ReportsAnUpstreamErrorAsFailed()
    {
      await using ScriptedSpeech scriptedSpeech = new() { OnAudio = [new SpeechEvent(SpeechEventKind.Error, "")] };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new(Audio(4));

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Ready, DictationMessages.Error(ErrorCodes.Failed)]);
    }

    public static async Task ReportsAFailedOpenWithItsCode()
    {
      await using ScriptedSpeech scriptedSpeech = new() { OpenSharedProblemDetails = AgentChatProblems.UpstreamFailed() };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new(Audio(4));

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldBe([DictationMessages.Error(ErrorCodes.Failed)]);
    }

    public static async Task EndsQuietlyWhenTheBrowserLeaves()
    {
      await using ScriptedSpeech scriptedSpeech = new() { OnAudio = [new SpeechEvent(SpeechEventKind.Interim, "Hel")] };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new(Audio(4), Closed());

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, Rate, CancellationToken.None);

      scriptedChannel.Sent.ShouldNotContain(message => message.Contains("\"done\"", StringComparison.Ordinal));
      scriptedChannel.Sent.ShouldNotContain(message => message.Contains("\"error\"", StringComparison.Ordinal));
      scriptedSpeech.Completes.ShouldBe(0);
      scriptedSpeech.Disposed.ShouldBeTrue();
    }

    public static async Task StopsRelayingPastTheLengthCap()
    {
      const int rate = 8000;
      const int frame = 64 * 1024;
      long limit = MaxAudioBytes(rate);
      int frames = (int)(limit / frame) + 3;
      await using ScriptedSpeech scriptedSpeech = new()
      {
        OnComplete = [new SpeechEvent(SpeechEventKind.UtteranceFinal, "Long note."), new SpeechEvent(SpeechEventKind.Done, "")]
      };
      using AgentChatAdmission agentChatAdmission = new();
      ScriptedChannel scriptedChannel = new([.. Enumerable.Range(0, frames).Select(_ => Audio(frame))]);

      await new DictationRelay(new FixedPrincipal(), scriptedSpeech, agentChatAdmission).RunAsync(scriptedChannel, rate, CancellationToken.None);

      scriptedSpeech.AudioBytes.ShouldBeLessThanOrEqualTo(limit);
      scriptedSpeech.Completes.ShouldBe(1);
      scriptedChannel.Sent[^1].ShouldBe(DictationMessages.Done("Long note."));
    }

    private static DictationFrame Audio(int count) => new(DictationFrameKind.Audio, count);

    private static DictationFrame Done() => new(DictationFrameKind.Done, 0);

    private static DictationFrame Closed() => new(DictationFrameKind.Closed, 0);

    private sealed class FixedPrincipal : ICurrentPrincipalAccessor
    {
      internal const string Key = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";

      private readonly PrincipalId? FixedPrincipalId;

      public FixedPrincipal(PrincipalId? principalId)
      {
        FixedPrincipalId = principalId;
      }

      public FixedPrincipal() : this(PrincipalId.From(Guid.Parse(Key)))
      {
      }

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(FixedPrincipalId);
    }

    private sealed class ScriptedChannel(params DictationFrame[] frames) : IDictationChannel
    {
      private readonly Queue<DictationFrame> Frames = new(frames);

      public List<string> Sent { get; } = [];

      public async ValueTask<DictationFrame> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken)
      {
        if (Frames.TryDequeue(out DictationFrame dictationFrame))
        {
          return dictationFrame;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new DictationFrame(DictationFrameKind.Closed, 0);
      }

      public ValueTask SendAsync(string json, CancellationToken cancellationToken)
      {
        lock (Sent)
        {
          Sent.Add(json);
        }

        return ValueTask.CompletedTask;
      }
    }

    private sealed class ScriptedSpeech : IAgentSpeechToText, IAgentSpeechSession
    {
      private readonly Channel<SpeechEvent> EventsChannel = Channel.CreateUnbounded<SpeechEvent>();

      public bool Configured { get; init; } = true;

      public SharedProblemDetails? OpenSharedProblemDetails { get; init; }

      public SpeechEvent[] OnAudio { get; init; } = [];

      public SpeechEvent[] OnComplete { get; init; } = [];

      public int Opens { get; private set; }

      public long AudioBytes { get; private set; }

      public int Completes { get; private set; }

      public bool Disposed { get; private set; }

      public Task<bool> IsConfiguredAsync(CancellationToken cancellationToken) => Task.FromResult(Configured);

      public Task<OneOf<IAgentSpeechSession, SharedProblemDetails>> OpenAsync(int sampleRate, CancellationToken cancellationToken)
      {
        Opens++;
        return OpenSharedProblemDetails is null
          ? Task.FromResult<OneOf<IAgentSpeechSession, SharedProblemDetails>>(this)
          : Task.FromResult<OneOf<IAgentSpeechSession, SharedProblemDetails>>(OpenSharedProblemDetails);
      }

      public ValueTask SendAudioAsync(ReadOnlyMemory<byte> audio, CancellationToken cancellationToken)
      {
        if (AudioBytes == 0)
        {
          foreach (SpeechEvent speechEvent in OnAudio)
          {
            EventsChannel.Writer.TryWrite(speechEvent);
          }
        }

        AudioBytes += audio.Length;
        return ValueTask.CompletedTask;
      }

      public ValueTask CompleteAsync(CancellationToken cancellationToken)
      {
        Completes++;
        foreach (SpeechEvent speechEvent in OnComplete)
        {
          EventsChannel.Writer.TryWrite(speechEvent);
        }

        return ValueTask.CompletedTask;
      }

      public async ValueTask<SpeechEvent?> ReceiveAsync(CancellationToken cancellationToken)
      {
        if (await EventsChannel.Reader.WaitToReadAsync(cancellationToken) && EventsChannel.Reader.TryRead(out SpeechEvent speechEvent))
        {
          return speechEvent;
        }

        return null;
      }

      public ValueTask DisposeAsync()
      {
        Disposed = true;
        EventsChannel.Writer.TryComplete();
        return ValueTask.CompletedTask;
      }
    }
  }

  [TestTag("Unit")]
  internal class XaiSpeechGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<XaiSpeechGiven>();

    public static async Task StreamUriIsWssPcmWithInterimResults()
    {
      Uri uri = XaiSpeech.StreamUri(null, 16000);

      uri.ToString().ShouldBe
      (
        "wss://api.x.ai/v1/stt?sample_rate=16000&encoding=pcm&interim_results=true&model=" + XaiChatDefaults.SpeechToTextModel
      );
      await Task.CompletedTask;
    }

    public static async Task StreamUriKeepsAPlainHttpEndpointOnWs()
    {
      Uri uri = XaiSpeech.StreamUri("http://localhost:5099/v1/", 48000);

      uri.Scheme.ShouldBe("ws");
      uri.Authority.ShouldBe("localhost:5099");
      uri.AbsolutePath.ShouldBe("/v1/stt");
      uri.Query.ShouldContain("sample_rate=48000");
      await Task.CompletedTask;
    }

    public static async Task StreamUriRefusesAnUnsupportedRate()
    {
      Should.Throw<ArgumentOutOfRangeException>(() => XaiSpeech.StreamUri(null, 12345));
      await Task.CompletedTask;
    }

    public static async Task ParseReadsEachEventKind()
    {
      XaiSpeech.Parse("""{"type":"transcript.partial","text":"Hel","is_final":false,"speech_final":false}""")
        .ShouldBe(new SpeechEvent(SpeechEventKind.Interim, "Hel"));
      XaiSpeech.Parse("""{"type":"transcript.partial","text":"Hello","is_final":true,"speech_final":false}""")
        .ShouldBe(new SpeechEvent(SpeechEventKind.ChunkFinal, "Hello"));
      XaiSpeech.Parse("""{"type":"transcript.partial","text":"Hello there.","is_final":true,"speech_final":true}""")
        .ShouldBe(new SpeechEvent(SpeechEventKind.UtteranceFinal, "Hello there."));
      XaiSpeech.Parse("""{"type":"transcript.done","text":"","words":[],"duration":3.0}""")
        .ShouldBe(new SpeechEvent(SpeechEventKind.Done, ""));
      XaiSpeech.Parse("""{"type":"transcript.created","id":"x"}""").SpeechEventKind.ShouldBe(SpeechEventKind.Ignored);
      await Task.CompletedTask;
    }

    public static async Task ParseDropsTheUpstreamErrorMessage()
    {
      XaiSpeech.Parse("""{"type":"error","message":"bad key xai-secret"}""")
        .ShouldBe(new SpeechEvent(SpeechEventKind.Error, ""));
      XaiSpeech.Parse("not json").SpeechEventKind.ShouldBe(SpeechEventKind.Error);
      await Task.CompletedTask;
    }

    public static async Task IsCreatedMatchesOnlyTheReadyEvent()
    {
      XaiSpeech.IsCreated("""{"type":"transcript.created","id":"x"}""").ShouldBeTrue();
      XaiSpeech.IsCreated("""{"type":"error","message":"no"}""").ShouldBeFalse();
      XaiSpeech.IsCreated("nope").ShouldBeFalse();
      await Task.CompletedTask;
    }
  }

  [TestTag("Unit")]
  internal class DictationTranscriptGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<DictationTranscriptGiven>();

    public static async Task BuildsTheTextInTheOrderXaiSends()
    {
      DictationTranscript dictationTranscript = new();
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Interim, "I want to unders-")).ShouldBeTrue();
      dictationTranscript.Text.ShouldBe("I want to unders-");
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Interim, "I want to understand why the voice input times out."));
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.ChunkFinal, "I want to understand why the voice"));
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Interim, "input times out. Please"));
      dictationTranscript.Text.ShouldBe("I want to understand why the voice input times out. Please");
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.ChunkFinal, "input times out. Please look."));
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.UtteranceFinal, "I want to understand why the voice input times out. Please look."));
      dictationTranscript.Text.ShouldBe("I want to understand why the voice input times out. Please look.");
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Interim, "Then list"));
      dictationTranscript.Text.ShouldBe("I want to understand why the voice input times out. Please look. Then list");
      dictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Done, "")).ShouldBeTrue();
      dictationTranscript.Text.ShouldBe("I want to understand why the voice input times out. Please look.");
      await Task.CompletedTask;
    }

    public static async Task UsesDoneTextOnlyWhenNothingElseArrived()
    {
      DictationTranscript emptyDictationTranscript = new();
      emptyDictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Done, "Short."));
      emptyDictationTranscript.Text.ShouldBe("Short.");

      DictationTranscript heardDictationTranscript = new();
      heardDictationTranscript.Apply(new SpeechEvent(SpeechEventKind.UtteranceFinal, "Heard."));
      heardDictationTranscript.Apply(new SpeechEvent(SpeechEventKind.Done, "Other."));
      heardDictationTranscript.Text.ShouldBe("Heard.");
      await Task.CompletedTask;
    }
  }

  [TestTag("Unit")]
  internal class DictationMessagesGiven
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<DictationMessagesGiven>();

    public static async Task WritesTheTypesTheBrowserReads()
    {
      using var readyJsonDocument = JsonDocument.Parse(DictationMessages.Ready);
      readyJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MessageTypes.Ready);

      using var partialJsonDocument = JsonDocument.Parse(DictationMessages.Partial("Say \"hi\""));
      partialJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MessageTypes.Partial);
      partialJsonDocument.RootElement.GetProperty("text").GetString().ShouldBe("Say \"hi\"");

      using var doneJsonDocument = JsonDocument.Parse(DictationMessages.Done("End."));
      doneJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MessageTypes.Done);

      using var errorJsonDocument = JsonDocument.Parse(DictationMessages.Error(ErrorCodes.TimedOut));
      errorJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe(MessageTypes.Error);
      errorJsonDocument.RootElement.GetProperty("code").GetString().ShouldBe(ErrorCodes.TimedOut);
      await Task.CompletedTask;
    }

    public static async Task ClientDoneIsTheTextTheRelayMatches()
    {
      using var doneJsonDocument = JsonDocument.Parse(ClientMessages.Done);
      doneJsonDocument.RootElement.GetProperty("type").GetString().ShouldBe("done");
      await Task.CompletedTask;
    }
  }
}
