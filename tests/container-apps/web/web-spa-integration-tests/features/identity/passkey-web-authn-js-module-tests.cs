#region Purpose
// Passkey JS interop uses on-demand import of web-authn.js named exports and returns typed ceremony results.
#endregion

#region Design
// Spa.WebAuthn.* string identifiers threw "'Spa' was undefined" when the host
// initializer list omitted Web.Spa. WebAuthnJsModule must call IJSRuntime identifier "import"
// with ./js/features/web-authn.js, then the named export.
// CreateCredentialAsync and GetCredentialAsync return OneOf<string, PasskeyCeremonyFailure>
// from BrowserCeremonyResult, normalizing empty or literal "undefined" error names to UnknownError
// and converting JSException to a typed failure instead of leaking raw exception strings.
// Host-free recording IJSRuntime — no HostGraph, no browser.
#endregion

namespace PasskeyWebAuthnJsModule_;

[TestTag("Unit")]
internal class Import_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Import_Given_>();

  public static async Task CreateCredential_Should_ImportModuleNotWindowSpa()
  {
    RecordingJsRuntime recordingJsRuntime = new();

    OneOf<string, PasskeyCeremonyFailure> result = await WebAuthnJsModule.CreateCredentialAsync
    (
      recordingJsRuntime,
      "{}",
      preferHybrid: false,
      CancellationToken.None
    );

    recordingJsRuntime.Identifiers.ShouldBe(["import"]);
    recordingJsRuntime.ImportedSpecifier.ShouldBe(WebAuthnJsModule.Specifier);
    recordingJsRuntime.RecordingModule.ExportNames.ShouldBe(["CreateCredential"]);
    result.IsT0.ShouldBeTrue();
    result.AsT0.ShouldContain("credentialId");
  }

  public static async Task GetCredential_Should_ImportModuleNotWindowSpa()
  {
    RecordingJsRuntime recordingJsRuntime = new();

    OneOf<string, PasskeyCeremonyFailure> result = await WebAuthnJsModule.GetCredentialAsync
    (
      recordingJsRuntime,
      "{}",
      preferHybrid: true,
      CancellationToken.None
    );

    recordingJsRuntime.Identifiers.ShouldBe(["import"]);
    recordingJsRuntime.ImportedSpecifier.ShouldBe("./js/features/web-authn.js");
    recordingJsRuntime.RecordingModule.ExportNames.ShouldBe(["GetCredential"]);
    result.IsT0.ShouldBeTrue();
    result.AsT0.ShouldContain("authenticatorData");
  }

  public static async Task CreateCredential_Given_BrowserFailure_Should_ReturnTypedFailure()
  {
    RecordingJsRuntime recordingJsRuntime = new()
    {
      RecordingModule =
      {
        NextBrowserCeremonyResult = new WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = false,
          Name = "InvalidStateError",
          Message = "The authenticator was previously registered."
        }
      }
    };

    OneOf<string, PasskeyCeremonyFailure> result = await WebAuthnJsModule.CreateCredentialAsync
    (
      recordingJsRuntime,
      "{}",
      preferHybrid: false,
      CancellationToken.None
    );

    result.IsT1.ShouldBeTrue();
    result.AsT1.Name.ShouldBe("InvalidStateError");
    result.AsT1.Message.ShouldBe("The authenticator was previously registered.");
  }

  public static async Task GetCredential_Given_BrowserFailure_Should_ReturnTypedFailure()
  {
    RecordingJsRuntime recordingJsRuntime = new()
    {
      RecordingModule =
      {
        NextBrowserCeremonyResult = new WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = false,
          Name = "NotAllowedError",
          Message = "The operation either timed out or was not allowed."
        }
      }
    };

    OneOf<string, PasskeyCeremonyFailure> result = await WebAuthnJsModule.GetCredentialAsync
    (
      recordingJsRuntime,
      "{}",
      preferHybrid: false,
      CancellationToken.None
    );

    result.IsT1.ShouldBeTrue();
    result.AsT1.Name.ShouldBe("NotAllowedError");
    result.AsT1.Message.ShouldBe("The operation either timed out or was not allowed.");
  }

  public static async Task GetCredential_Given_MissingOrUndefinedErrorName_Should_NormalizeToUnknownError()
  {
    RecordingJsRuntime recordingJsRuntime = new()
    {
      RecordingModule =
      {
        NextBrowserCeremonyResult = new WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = false,
          Name = "undefined",
          Message = null
        }
      }
    };

    OneOf<string, PasskeyCeremonyFailure> result = await WebAuthnJsModule.GetCredentialAsync
    (
      recordingJsRuntime,
      "{}",
      preferHybrid: false,
      CancellationToken.None
    );

    result.IsT1.ShouldBeTrue();
    result.AsT1.Name.ShouldBe(PasskeyCeremonyFailure.UnknownErrorName);
    result.AsT1.Message.ShouldBe(string.Empty);
  }

  public static async Task GetCredential_Given_JsException_Should_ReturnTypedFailure()
  {
    RecordingJsRuntime recordingJsRuntime = new()
    {
      RecordingModule =
      {
        NextException = new JSException("Failed to fetch dynamically imported module\nundefined")
      }
    };

    OneOf<string, PasskeyCeremonyFailure> result = await WebAuthnJsModule.GetCredentialAsync
    (
      recordingJsRuntime,
      "{}",
      preferHybrid: false,
      CancellationToken.None
    );

    result.IsT1.ShouldBeTrue();
    result.AsT1.Name.ShouldBe("JSException");
  }

  public static Task CallSites_Should_NotUseSpaWebAuthnStringIdentifiers()
  {
    string repoRoot = FindRepoRoot();
    string[] files =
    [
      Path.Combine(repoRoot, "source/container-apps/web/projects/web-spa/services/passkey-ceremony-client.cs"),
      Path.Combine
      (
        repoRoot,
        "source/container-apps/web/projects/web-spa/features/identity/credentials-state/credentials-state.add-passkey.cs"
      ),
      Path.Combine
      (
        repoRoot,
        "source/container-apps/web/projects/web-spa/features/identity/credentials-state/credentials-state.add-existing-passkey.cs"
      )
    ];

    foreach (string file in files)
    {
      File.Exists(file).ShouldBeTrue(file);
      string source = File.ReadAllText(file);
      source.ShouldNotContain("Spa.WebAuthn");
    }

    return Task.CompletedTask;
  }

  private static string FindRepoRoot()
  {
    DirectoryInfo? directoryInfo = new(AppContext.BaseDirectory);
    while (directoryInfo is not null)
    {
      if (File.Exists(Path.Combine(directoryInfo.FullName, "source", "Directory.Build.props")))
      {
        return directoryInfo.FullName;
      }

      directoryInfo = directoryInfo.Parent;
    }

    throw new InvalidOperationException("Could not locate repo root from " + AppContext.BaseDirectory);
  }

  private sealed class RecordingJsRuntime : IJSRuntime
  {
    public List<string> Identifiers { get; } = [];
    public string? ImportedSpecifier { get; private set; }
    public RecordingModule RecordingModule { get; } = new();

#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>
    (
      string identifier,
      CancellationToken cancellationToken,
      object?[]? args
    )
    {
      Identifiers.Add(identifier);
      if (identifier == "import")
      {
        ImportedSpecifier = args is { Length: > 0 } ? args[0] as string : null;
        return ValueTask.FromResult((TValue)(object)RecordingModule);
      }

      throw new InvalidOperationException($"Unexpected identifier '{identifier}'.");
    }
  }

  private sealed class RecordingModule : IJSObjectReference
  {
    public List<string> ExportNames { get; } = [];
    public WebAuthnJsModule.BrowserCeremonyResult? NextBrowserCeremonyResult { get; set; }
    public Exception? NextException { get; set; }

#pragma warning disable BL0016
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
      InvokeAsync<TValue>(identifier, CancellationToken.None, args);
#pragma warning restore BL0016

    public ValueTask<TValue> InvokeAsync<TValue>
    (
      string identifier,
      CancellationToken cancellationToken,
      object?[]? args
    )
    {
      ExportNames.Add(identifier);
      if (NextException is not null)
      {
        throw NextException;
      }

      WebAuthnJsModule.BrowserCeremonyResult browserCeremonyResult = NextBrowserCeremonyResult ?? identifier switch
      {
        "CreateCredential" => new WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = true,
          CredentialJson = """{"credentialId":"cid","clientDataJson":"cdj","attestationObject":"att"}"""
        },
        "GetCredential" => new WebAuthnJsModule.BrowserCeremonyResult
        {
          Ok = true,
          CredentialJson =
            """{"credentialId":"cid","clientDataJson":"cdj","authenticatorData":"ad","signature":"sig","userHandle":null}"""
        },
        _ => throw new InvalidOperationException($"Unexpected export '{identifier}'.")
      };
      return ValueTask.FromResult((TValue)(object)browserCeremonyResult);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
  }
}
