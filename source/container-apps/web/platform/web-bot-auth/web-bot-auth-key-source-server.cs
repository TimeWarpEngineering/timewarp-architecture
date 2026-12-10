#region Purpose
// Process-wide Web Bot Auth key: the configured Ed25519 key, or one ephemeral key when that is allowed.
#endregion

#region Design
// Registered as a singleton from WebServerSettings, so the directory and every signing handler share
// one key. The first read loads it. A rotation is a process restart.
// Development, Testing, or AllowEphemeralKey mints an in-memory key when no material is configured.
// Production with no key leaves CurrentWebBotAuthKey null: the directory returns 503 and the handler throws.
// The key object is internal. This type is public so the handler's public constructor can take it
// (ActivatorUtilities only considers public constructors, and a public constructor cannot take an
// internal type).
#endregion

namespace TimeWarp.Architecture.WebBotAuth;

public sealed partial class WebBotAuthKeySource
{
  private readonly Lazy<WebBotAuthKey?> KeyLazy;

  public WebBotAuthKeySource(
    IOptions<WebBotAuthOptions> webBotAuthOptions,
    IHostEnvironment hostEnvironment,
    ILogger<WebBotAuthKeySource> logger)
  {
    ArgumentNullException.ThrowIfNull(webBotAuthOptions);
    ArgumentNullException.ThrowIfNull(hostEnvironment);
    ArgumentNullException.ThrowIfNull(logger);
    KeyLazy = new Lazy<WebBotAuthKey?>(() => Load(webBotAuthOptions.Value, hostEnvironment, logger));
  }

  internal WebBotAuthKey? CurrentWebBotAuthKey => KeyLazy.Value;

  private static WebBotAuthKey? Load(WebBotAuthOptions webBotAuthOptions, IHostEnvironment hostEnvironment, ILogger logger)
  {
    bool hasPem = webBotAuthOptions.PrivateKeyPem is not null;
    bool hasPath = webBotAuthOptions.PrivateKeyPemPath is not null;
    bool hasJwk = webBotAuthOptions.PrivateKeyJwk is not null;
    int sources = (hasPem ? 1 : 0) + (hasPath ? 1 : 0) + (hasJwk ? 1 : 0);
    if (sources > 1)
    {
      throw new InvalidOperationException("Set only one of WebBotAuthOptions:PrivateKeyPem, PrivateKeyPemPath, and PrivateKeyJwk.");
    }

    if (sources == 1)
    {
      if (hasPem) return WebBotAuthKey.FromPem(webBotAuthOptions.PrivateKeyPem!, webBotAuthOptions.KeyId);
      if (hasPath) return WebBotAuthKey.FromPemFile(webBotAuthOptions.PrivateKeyPemPath!, webBotAuthOptions.KeyId);
      return WebBotAuthKey.FromJwk(webBotAuthOptions.PrivateKeyJwk!, webBotAuthOptions.KeyId);
    }

    if (hostEnvironment.IsDevelopment()
      || hostEnvironment.IsEnvironment("Testing")
      || webBotAuthOptions.AllowEphemeralKey)
    {
      LogEphemeralKey(logger);
      return WebBotAuthKey.Ephemeral(webBotAuthOptions.KeyId);
    }

    LogMissingKey(logger);
    return null;
  }

  [LoggerMessage(
    EventId = 1,
    Level = LogLevel.Information,
    Message = "Web Bot Auth is using an ephemeral Ed25519 key. Set WebBotAuthOptions:PrivateKeyPem, PrivateKeyPemPath, or PrivateKeyJwk before production.")]
  private static partial void LogEphemeralKey(ILogger logger);

  [LoggerMessage(
    EventId = 2,
    Level = LogLevel.Warning,
    Message = "Web Bot Auth has no signing key. /.well-known/http-message-signatures-directory returns 503 and outbound signing refuses the request.")]
  private static partial void LogMissingKey(ILogger logger);
}
