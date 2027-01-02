#region Purpose
// Select exactly one configured provider before the host starts accepting requests.
#endregion

namespace TimeWarp.Architecture.Blobs;

public sealed record BlobProvider(string? ConnectionString, string? Root, bool Memory)
{
  public static BlobProvider Select(IConfiguration configuration, bool durableMetadata)
  {
    ArgumentNullException.ThrowIfNull(configuration);
    string? connection = Value(configuration["BlobStore:ConnectionString"]) ?? Value(configuration["FeedbackAttachments:ConnectionString"]);
    string? root = Value(configuration["BlobStore:Root"]);
    string? provider = Value(configuration["BlobStore:Provider"]);
    bool memory = string.Equals(provider, "Memory", StringComparison.OrdinalIgnoreCase);
    if (provider is not null && !memory)
    {
      throw new InvalidOperationException("Only Memory requires an explicit BlobStore:Provider.");
    }

    if ((connection is not null && root is not null) || (memory && (connection is not null || root is not null)))
    {
      throw new InvalidOperationException("Configure only one blob provider.");
    }

    if (memory && durableMetadata)
    {
      throw new InvalidOperationException("Memory cannot back durable blob metadata.");
    }

    return new BlobProvider(connection, root, memory);
  }

  private static string? Value(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
