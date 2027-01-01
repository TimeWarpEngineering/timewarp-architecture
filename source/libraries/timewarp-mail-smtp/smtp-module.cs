#region Purpose
// Register the optional SMTP relay behind the delivery fence.
#endregion

namespace TimeWarp.Mail.Smtp;

public sealed class SmtpOptions
{
  public string? Host { get; set; }
  public int Port { get; set; } = 587;
  public string? Username { get; set; }
  public string? Password { get; set; }
}

public sealed class SmtpModule : IModule
{
  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    serviceCollection.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
    serviceCollection.AddOptions<MailOptions>().Validate(mailOptions =>
      mailOptions.Sender != "Smtp" || mailOptions.IsFenced, "Unrestricted SMTP requires a bounce intake.");
    serviceCollection.AddKeyedScoped<ILiveEmailTransport, SmtpTransport>("Smtp");
  }
}
