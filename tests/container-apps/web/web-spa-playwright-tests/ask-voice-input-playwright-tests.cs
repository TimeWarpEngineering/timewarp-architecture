#region Purpose
// Browser proof of the Ask microphone: the button is in the composer, a
// refused microphone shows the denied sentence and a retry name, a dictation streams a live
// preview into the composer and stop replaces it with the final text without sending, a dropped
// socket and each server error show their sentence, and a late transcript after New conversation
// does not land. While an answer streams the button waits, except to stop a recording.
#endregion

#region Design
// Same host as AskFocus (in-process Web.Server, fake upstream, mock principal). The microphone
// is a stub that returns an oscillator stream, so the real worklet, socket, and relay run: the
// fake upstream answers the first audio frame with the interim "Voice" and the stop with
// TranscribeAgentAudio.FakeTranscript. The failure cases route the dictation socket instead
// (RouteWebSocketAsync without ConnectToServer): it closes at once, or it says ready and answers
// done with an error code, or it holds the final text until the test releases it. The routed
// server messages are built from TranscribeAgentAudio so the test does not copy the protocol.
// AwaitingInput uses the same TurnInProgress check as Streaming, so this file does not stage an
// approval card. This file is a project test, not a Jaribu runfile. CI runs it with the
// Playwright suite.
#endregion

namespace AskVoiceInputPlaywright_;

internal class AskVoiceInput_Given_Wasm
{
  private const string MockPrincipalId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa";
  private const string ComposerSelector = ".twe-agent-ask .sc-ai-input__textarea";
  private const string MicSelector = "[data-qa=AskVoiceInput]";

  private static readonly Regex StreamUrlRegex = new(Regex.Escape(TranscribeAgentAudio.StreamPath), RegexOptions.None, TimeSpan.FromSeconds(1));

  private const string DeniedScript = """
    (() => {
      const devices = navigator.mediaDevices;
      if (!devices) {
        return;
      }

      devices.getUserMedia = () => Promise.reject(new DOMException("denied", "NotAllowedError"));
    })();
    """;

  private const string MicrophoneScript = """
    (() => {
      const devices = navigator.mediaDevices || {};
      devices.getUserMedia = async () => {
        const context = new AudioContext();
        const tone = context.createOscillator();
        const sink = context.createMediaStreamDestination();
        tone.connect(sink);
        tone.start();
        return sink.stream;
      };
      navigator.mediaDevices = devices;
    })();
    """;

  private static string Ready => $$"""{"type":"{{TranscribeAgentAudio.MessageTypes.Ready}}"}""";

  private static string Error(string code) =>
    $$"""{"type":"{{TranscribeAgentAudio.MessageTypes.Error}}","code":"{{code}}"}""";

  private static string Done(string text) =>
    $$"""{"type":"{{TranscribeAgentAudio.MessageTypes.Done}}","text":"{{text}}"}""";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<AskVoiceInput_Given_Wasm>();

  public static async Task Button_Shows_Denied_Streams_A_Preview_And_Inserts_On_Stop()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(services =>
    {
      services.PostConfigure<AiChatOptions>(options =>
      {
        options.UseFakeUpstream = true;
        options.ApiKey = "playwright-placeholder-key";
        options.Endpoint = AiChatDefaults.DefaultEndpoint;
        options.Model = AiChatDefaults.DefaultModel;
      });
    });

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using (IBrowserContext deniedBrowserContext = await OpenAsync(browser, DeniedScript))
    {
      IPage page = deniedBrowserContext.Pages[0];
      ILocator micLocator = page.Locator(MicSelector);
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Dictate);
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-pressed", "false");
      await micLocator.ClickAsync();
      await Assertions.Expect(page.Locator("[data-qa=AskVoiceStatus]")).ToHaveTextAsync(AskVoiceCopy.Denied);
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Retry);
      (await page.Locator(ComposerSelector).InputValueAsync()).ShouldBeEmpty();
    }

    await using (IBrowserContext droppedBrowserContext = await OpenAsync(browser, MicrophoneScript))
    {
      IPage page = droppedBrowserContext.Pages[0];
      int sockets = 0;
      await page.RouteWebSocketAsync(StreamUrlRegex, async socket =>
      {
        Interlocked.Increment(ref sockets);
        await socket.CloseAsync();
      });
      ILocator locator = page.Locator(MicSelector);
      await locator.ClickAsync();
      await Assertions.Expect(page.Locator("[data-qa=AskVoiceStatus]")).ToHaveTextAsync(AskVoiceCopy.Failed);
      await Assertions.Expect(locator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Retry);
      await locator.ClickAsync();
      await Assertions.Expect(locator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
      await Assertions.Expect(page.Locator("[data-qa=AskVoiceStatus]")).ToHaveTextAsync(AskVoiceCopy.Failed);
      sockets.ShouldBe(2);
    }

    await using IBrowserContext recordedBrowserContext = await OpenAsync(browser, MicrophoneScript);
    IPage askPage = recordedBrowserContext.Pages[0];
    ILocator inputLocator = askPage.Locator(ComposerSelector);
    await inputLocator.FillAsync("Please");
    ILocator micButtonLocator = askPage.Locator(MicSelector);
    await micButtonLocator.ClickAsync();
    await Assertions.Expect(micButtonLocator).ToHaveAttributeAsync("aria-pressed", "true");
    await Assertions.Expect(micButtonLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
    string elapsed = await askPage.Locator("[data-qa=AskVoiceElapsed]").InnerTextAsync();
    IsElapsed(elapsed).ShouldBeTrue(elapsed);
    await Assertions.Expect(inputLocator).ToHaveValueAsync("Please Voice");
    await micButtonLocator.ClickAsync();
    await Assertions.Expect(inputLocator).ToHaveValueAsync("Please " + TranscribeAgentAudio.FakeTranscript);
    await Assertions.Expect(inputLocator).ToBeFocusedAsync();
    await Assertions.Expect(micButtonLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Dictate);
    (await askPage.Locator("[data-qa=AskVoiceStatus]").CountAsync()).ShouldBe(0);

    await askPage.RouteAsync("**/api/agent-chat/completions", async route =>
    {
      await Task.Delay(1500);
      await route.ContinueAsync();
    });
    await askPage.Locator(".twe-agent-ask .sc-ai-input__send").ClickAsync();
    await Assertions.Expect(askPage.Locator("[data-qa=AskStop]")).ToBeVisibleAsync();
    await Assertions.Expect(micButtonLocator).ToBeDisabledAsync();
    await Assertions.Expect(askPage.Locator("[data-qa=AskStop]")).ToBeHiddenAsync();
    await Assertions.Expect(micButtonLocator).ToBeEnabledAsync();
  }

  public static async Task Server_Errors_Show_Their_Sentence_And_Stop_Works_While_Streaming()
  {
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(services =>
    {
      services.PostConfigure<AiChatOptions>(options =>
      {
        options.UseFakeUpstream = true;
        options.ApiKey = "playwright-placeholder-key";
        options.Endpoint = AiChatDefaults.DefaultEndpoint;
        options.Model = AiChatDefaults.DefaultModel;
      });
    });

    IBrowser browser = (await PlaywrightBrowserSession.GetAsync()).Inner;
    await using (IBrowserContext refusedBrowserContext = await OpenAsync(browser, MicrophoneScript))
    {
      IPage askPage = refusedBrowserContext.Pages[0];
      string answer = TranscribeAgentAudio.ErrorCodes.NoSpeech;
      await askPage.RouteWebSocketAsync(StreamUrlRegex, socket =>
      {
        socket.OnMessage(frame =>
        {
          if (frame.Text == TranscribeAgentAudio.ClientMessages.Done)
          {
            socket.Send(Error(answer));
          }
        });
        socket.Send(Ready);
      });
      await askPage.RouteAsync("**/api/agent-chat/completions", async route =>
      {
        await Task.Delay(5000);
        await route.ContinueAsync();
      });

      ILocator inputLocator = askPage.Locator(ComposerSelector);
      await inputLocator.FillAsync("Please");
      ILocator micLocator = askPage.Locator(MicSelector);
      await micLocator.ClickAsync();
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
      await micLocator.ClickAsync();
      await Assertions.Expect(askPage.Locator("[data-qa=AskVoiceStatus]")).ToHaveTextAsync(AskVoiceCopy.NoSpeech);
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Retry);

      answer = TranscribeAgentAudio.ErrorCodes.TimedOut;
      await micLocator.ClickAsync();
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
      await micLocator.ClickAsync();
      await Assertions.Expect(askPage.Locator("[data-qa=AskVoiceStatus]")).ToHaveTextAsync(AskVoiceCopy.TimedOut);

      await micLocator.ClickAsync();
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-pressed", "true");
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
      await askPage.Locator(".twe-agent-ask .sc-ai-input__send").ClickAsync();
      await Assertions.Expect(askPage.Locator("[data-qa=AskStop]")).ToBeVisibleAsync();
      await Assertions.Expect(micLocator).ToBeEnabledAsync();
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
      await micLocator.ClickAsync();
      await Assertions.Expect(micLocator).ToHaveAttributeAsync("aria-pressed", "false");
      await Assertions.Expect(micLocator).ToBeDisabledAsync();
      await Assertions.Expect(askPage.Locator("[data-qa=AskStop]")).ToBeVisibleAsync();
    }

    await using (IBrowserContext keylessBrowserContext = await OpenAsync(browser, MicrophoneScript))
    {
      IPage otherAskPage = keylessBrowserContext.Pages[0];
      await otherAskPage.RouteWebSocketAsync(StreamUrlRegex, socket => socket.Send(Error(TranscribeAgentAudio.ErrorCodes.NeedsKey)));
      ILocator locator = otherAskPage.Locator(MicSelector);
      await locator.ClickAsync();
      await Assertions.Expect(otherAskPage.Locator("[data-qa=AskVoiceStatus]")).ToHaveTextAsync(AskVoiceCopy.NeedsKey);
      await Assertions.Expect(locator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Retry);
    }

    await using IBrowserContext closingBrowserContext = await OpenAsync(browser, MicrophoneScript);
    IPage page = closingBrowserContext.Pages[0];
    TaskCompletionSource releasedTaskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    await page.RouteWebSocketAsync(StreamUrlRegex, socket =>
    {
      socket.OnMessage(frame =>
      {
        if (frame.Text == TranscribeAgentAudio.ClientMessages.Done)
        {
          _ = releasedTaskCompletionSource.Task.ContinueWith(_ => socket.Send(Done(TranscribeAgentAudio.FakeTranscript)), TaskScheduler.Default);
        }
      });
      socket.Send(Ready);
    });
    ILocator composerLocator = page.Locator(ComposerSelector);
    await composerLocator.FillAsync("Keep");
    ILocator microphoneLocator = page.Locator(MicSelector);
    await microphoneLocator.ClickAsync();
    await Assertions.Expect(microphoneLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Stop);
    await microphoneLocator.ClickAsync();
    await Assertions.Expect(microphoneLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Transcribing);
    await page.Locator("[data-qa=AskNewConversation]").ClickAsync();
    await Assertions.Expect(microphoneLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Dictate);
    releasedTaskCompletionSource.SetResult();
    await Task.Delay(500);
    await Assertions.Expect(microphoneLocator).ToHaveAttributeAsync("aria-label", AskVoiceCopy.Dictate);
    string value = await composerLocator.InputValueAsync();
    value.ShouldNotContain(TranscribeAgentAudio.FakeTranscript);
    (await page.Locator("[data-qa=AskVoiceStatus]").CountAsync()).ShouldBe(0);
  }

  private static async Task<IBrowserContext> OpenAsync(IBrowser browser, string script)
  {
    IBrowserContext browserContext = await browser.NewContextAsync(new BrowserNewContextOptions
    {
      IgnoreHTTPSErrors = true,
      ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
      Locale = "en-US",
      ExtraHTTPHeaders = new Dictionary<string, string>
      {
        ["X-TimeWarp-Mock-Principal-Id"] = MockPrincipalId,
      },
    });
    await browserContext.AddInitScriptAsync(script);
    IPage page = await browserContext.NewPageAsync();
    page.SetDefaultTimeout(30_000);
    await page.GotoAsync(InProcTestPorts.WebHostUrl, new PageGotoOptions
    {
      WaitUntil = WaitUntilState.DOMContentLoaded,
      Timeout = 120_000,
    });
    ILocator buttonLocator = page.Locator("[data-qa=AskAiButton]");
    await buttonLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 120_000 });
    ILocator inputLocator = page.Locator(ComposerSelector);
    bool opened = false;
    for (int attempt = 0; attempt < 15 && !opened; attempt++)
    {
      await buttonLocator.ClickAsync();
      try
      {
        await inputLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 4_000 });
        opened = true;
      }
      catch (TimeoutException)
      {
      }
    }

    opened.ShouldBeTrue("The top-bar Ask button did not open the panel with a composer");
    await page.Locator(MicSelector).WaitForAsync();
    return browserContext;
  }

  private static bool IsElapsed(string text)
  {
    int colon = text.IndexOf(':', StringComparison.Ordinal);
    if (colon < 1 || text.Length != colon + 3)
    {
      return false;
    }

    for (int index = 0; index < text.Length; index++)
    {
      if (index == colon)
      {
        continue;
      }

      if (!char.IsAsciiDigit(text[index]))
      {
        return false;
      }
    }

    return true;
  }
}
