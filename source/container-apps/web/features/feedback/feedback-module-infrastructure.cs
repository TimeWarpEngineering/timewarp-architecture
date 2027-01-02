#region Purpose
// Bind Feedback to the shared store, retaining the existing private Azure container.
#endregion

namespace TimeWarp.Architecture.Features.Feedback.Infrastructure;

public sealed class FeedbackModule : IModule
{
  public const string DefaultContainerName = "feedback-attachments";

  public static void ConfigureServices(IServiceCollection serviceCollection, IConfiguration configuration)
  {
    serviceCollection.AddScoped<FeedbackOwnerNames>();
    serviceCollection.AddSingleton<UnavailableFeedbackStorage>();
    serviceCollection.AddSingleton<IFeedbackStore>(static serviceProvider => serviceProvider.GetRequiredService<UnavailableFeedbackStorage>());
    serviceCollection.AddSingleton<IFeedbackAttachmentStore>(static serviceProvider => serviceProvider.GetRequiredService<UnavailableFeedbackStorage>());
    var blobProvider = BlobProvider.Select(configuration, durableMetadata: false);
    if (blobProvider.Memory)
    {
      serviceCollection.AddSingleton<IBlobStore>(new MemoryBlobStore("feedback", TimeProvider.System));
      return;
    }

    if (blobProvider.Root is string root)
    {
      serviceCollection.AddSingleton<IBlobStore>(new FileBlobStore("feedback", TimeProvider.System, root));
      return;
    }

    if (blobProvider.ConnectionString is not string connectionString)
    {
      serviceCollection.AddSingleton<IBlobStore>(static serviceProvider => serviceProvider.GetRequiredService<UnavailableFeedbackStorage>());
      return;
    }

    string containerName = configuration["BlobStore:ContainerName"] ?? configuration["FeedbackAttachments:ContainerName"] ?? "";
    if (string.IsNullOrWhiteSpace(containerName))
    {
      containerName = DefaultContainerName;
    }

    ValidateContainerName(containerName);
    serviceCollection.AddSingleton<IBlobStore>(new AzureBlobStore("feedback", TimeProvider.System, new BlobContainerClient(connectionString, containerName)));
  }

  private static void ValidateContainerName(string name)
  {
    if (name.Length is < 3 or > 63)
    {
      throw new InvalidOperationException(
        $"FeedbackAttachments:ContainerName '{name}' must be 3 to 63 characters.");
    }

    if (name[0] == '-' || name[^1] == '-')
    {
      throw new InvalidOperationException(
        $"FeedbackAttachments:ContainerName '{name}' must not start or end with a hyphen.");
    }

    bool previousHyphen = false;
    foreach (char character in name)
    {
      bool allowed = character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-';
      if (!allowed || (character == '-' && previousHyphen))
      {
        throw new InvalidOperationException(
          $"FeedbackAttachments:ContainerName '{name}' must be lowercase letters, digits, and single hyphens.");
      }

      previousHyphen = character == '-';
    }
  }
}
