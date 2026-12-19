#region Purpose
// EF Core mapping for a profile avatar: one bytea row per profile, cascade-deleted with it.
#endregion

#region Design
// This plain payload row shares the schema generated from ProfilesModel. Its placement is a
// modelled «Row» of its own, not part of the Profile aggregate; task 638-010 ports it.
// The bytes stay out of the profile aggregate's load.
// Same schema as Profile ("profiles"), table "profile_avatars". The profile id is the primary
// key and a foreign key to profiles.profiles with cascade delete. Content is bytea.
// GetHashAsync projects the hash column, so a profile read does not load the bytes. Columns
// stay PascalCase. The hash and content-type lengths are the shared rule constants.
#endregion

namespace TimeWarp.Architecture.Features.Profiles.Infrastructure;

public sealed class ProfileAvatarEntityTypeConfiguration : IEntityTypeConfiguration<ProfileAvatar>
{
  public const string TableName = "profile_avatars";

  public void Configure(EntityTypeBuilder<ProfileAvatar> builder)
  {
    builder.ToTable(TableName, ProfileEntityTypeConfiguration.SchemaName);
    builder.HasKey(avatar => avatar.ProfileId);

    builder.Property(avatar => avatar.ProfileId)
      .HasConversion(
        id => id.Value,
        value => ProfileId.From(value))
      .ValueGeneratedNever();

    builder.Property(avatar => avatar.ContentType)
      .HasMaxLength(TimeWarp.Architecture.Features.Profiles.ProfileAvatarRules.ContentTypeMaxLength)
      .IsRequired();

    builder.Property(avatar => avatar.Hash)
      .HasMaxLength(TimeWarp.Architecture.Features.Profiles.ProfileAvatarRules.HashHexLength)
      .IsRequired();

    builder.Property(avatar => avatar.Bytes)
      .HasColumnType("bytea")
      .IsRequired();

    builder.Property(avatar => avatar.UpdatedAtUtc)
      .IsRequired();

    builder.HasOne<Profile>()
      .WithOne()
      .HasForeignKey<ProfileAvatar>(avatar => avatar.ProfileId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
