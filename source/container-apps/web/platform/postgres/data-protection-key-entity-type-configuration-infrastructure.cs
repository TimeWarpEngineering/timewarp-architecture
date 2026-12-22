#region Purpose
// Maps the ASP.NET Data Protection key ring onto Postgres.
#endregion

#region Design
// Schema data_protection, table keys. Columns stay Id, FriendlyName, and Xml: those are the names
// PersistKeysToDbContext reads. Xml is required. The application name that isolates rings lives
// on DataProtectionDefaults, not on this table.
#endregion

namespace TimeWarp.Architecture.Persistence;

public sealed class DataProtectionKeyEntityTypeConfiguration : IEntityTypeConfiguration<DataProtectionKey>
{
  public const string SchemaName = "data_protection";

  public const string TableName = "keys";

  public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
  {
    builder.ToTable(TableName, SchemaName);
    builder.HasKey(dataProtectionKey => dataProtectionKey.Id);
    builder.Property(dataProtectionKey => dataProtectionKey.Xml).IsRequired();
  }
}
