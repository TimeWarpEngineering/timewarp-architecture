#region Purpose
// Prove service-defaults log redaction erases classified DevelopmentEmailSender values before both
// an in-process log provider (FakeLogger) and the OpenTelemetry log export pipeline see them.
#endregion

#region Design
// Builds a plain HostApplicationBuilder with AddServiceDefaults (no web host, no OTLP
// endpoint) so the real EnableRedaction + AddRedaction wiring runs. A capturing BaseExporter is
// attached through ConfigureOpenTelemetryLoggerProvider: it sits at the same point the OTLP exporter
// would, so an erased attribute there means an erased attribute on the wire. The recipient
// ([PersonalData]) and body ([SensitiveData]) must be absent; the unclassified subject must survive,
// which proves the message itself was logged and only the classified values were erased.
#endregion

namespace DevelopmentEmailSender_;

internal class SendAsync_Should
{
  private const string Recipient = "client.person@example.com";
  private const string Subject = "Quarterly statement ready";
  private const string Body = "Account 12345678 balance details";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<SendAsync_Should>();

  public static async Task Redact_Classified_Values_Before_Log_Providers_And_Otel_Export()
  {
    CapturingLogExporter capturingLogExporter = new();
    HostApplicationBuilder hostApplicationBuilder = Host.CreateApplicationBuilder(
      new HostApplicationBuilderSettings { EnvironmentName = Environments.Production, DisableDefaults = true });
    hostApplicationBuilder.AddServiceDefaults();
    hostApplicationBuilder.Logging.SetMinimumLevel(LogLevel.Debug);
    hostApplicationBuilder.Logging.AddFakeLogging();
    hostApplicationBuilder.Services.ConfigureOpenTelemetryLoggerProvider(
      loggerProviderBuilder => loggerProviderBuilder.AddProcessor(new SimpleLogRecordExportProcessor(capturingLogExporter)));
    hostApplicationBuilder.Services.Configure<MailOptions>(_ => { });
    hostApplicationBuilder.Services.AddSingleton<DevelopmentEmailSender>();

    using (IHost host = hostApplicationBuilder.Build())
    {
      await host.Services.GetRequiredService<DevelopmentEmailSender>()
        .SendAsync(new EmailMessage(Recipient, Subject, Body));

      IReadOnlyList<FakeLogRecord> records = host.Services.GetFakeLogCollector().GetSnapshot();
      FakeLogRecord mailFakeLogRecord = records.Single(fakeLogRecord => fakeLogRecord.Id.Id == 1);
      mailFakeLogRecord.GetStructuredStateValue("To").ShouldBe(string.Empty);
      mailFakeLogRecord.GetStructuredStateValue("Subject").ShouldBe(Subject);
      FakeLogRecord bodyFakeLogRecord = records.Single(fakeLogRecord => fakeLogRecord.Id.Id == 2);
      bodyFakeLogRecord.GetStructuredStateValue("Body").ShouldBe(string.Empty);
      foreach (FakeLogRecord fakeLogRecord in records)
      {
        fakeLogRecord.Message.ShouldNotContain(Recipient);
        fakeLogRecord.Message.ShouldNotContain(Body);
      }
    }

    capturingLogExporter.Exported.ShouldContain(text => text.Contains(Subject, StringComparison.Ordinal));
    capturingLogExporter.Exported.ShouldAllBe(text => !text.Contains(Recipient, StringComparison.Ordinal));
    capturingLogExporter.Exported.ShouldAllBe(text => !text.Contains(Body, StringComparison.Ordinal));
  }

  private sealed class CapturingLogExporter : BaseExporter<LogRecord>
  {
    public List<string> Exported { get; } = [];

    public override ExportResult Export(in Batch<LogRecord> batch)
    {
      foreach (LogRecord logRecord in batch)
      {
        IEnumerable<string> attributes = (logRecord.Attributes ?? [])
          .Select(keyValuePair => $"{keyValuePair.Key}={keyValuePair.Value}");
        Exported.Add($"{logRecord.FormattedMessage} | {logRecord.Body} | {string.Join(", ", attributes)}");
      }

      return ExportResult.Success;
    }
  }
}
