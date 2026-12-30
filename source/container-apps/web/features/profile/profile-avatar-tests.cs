#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include ../../platform/authorization/caller-permission-check-fakes-tests.cs
#:property PublishAot=false

#region Purpose
// Jaribu runfile: profile avatar rules, header sniffing, prompt text, and handler round-trip.
#endregion

#region Design
// Image fixtures are headers, not decodable pictures. The checker stops at the frame size.
// A padded file of exactly MaxBytes is still accepted. The handler test uses the in-memory
// stores, so it does not need Postgres.
// No NoWarn preamble. The test classes are internal, so CA1707 does not see the Jaribu
// underscores. StubPrincipal uses a block-body constructor (IDE0021). PrincipalId.From is
// var because the type is apparent (IDE0007). The other canonical preamble ids do not fire.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Profiles
{

  using System.Buffers.Binary;
  using System.Globalization;
  using System.Text;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Domain")]
  internal class ProfileAvatar_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ProfileAvatar_Given_>();

    public static Task Create_rejects_null_bytes_and_missing_text()
    {
      var profileId = ProfileId.New();
      DateTimeOffset now = DateTimeOffset.UtcNow;
      Should.Throw<ArgumentNullException>(() => Infrastructure.ProfileAvatar.Create(profileId, "image/png", "hash", null!, now)).ParamName.ShouldBe("bytes");
      Should.Throw<ArgumentException>(() => Infrastructure.ProfileAvatar.Create(profileId, " ", "hash", [1], now));
      Should.Throw<ArgumentException>(() => Infrastructure.ProfileAvatar.Create(profileId, "image/png", "", [1], now));
      return Task.CompletedTask;
    }
  }

  [TestTag("Contracts")]
  internal class ProfileAvatarRules_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ProfileAvatarRules_Given_>();

    public static Task Valid_images_at_the_boundaries_are_accepted()
    {
      Accept(AvatarImages.Png(128), ProfileAvatarRules.Png, 128);
      Accept(AvatarImages.Png(512), ProfileAvatarRules.Png, 512);
      Accept(AvatarImages.Jpeg(128, 0xC0), ProfileAvatarRules.Jpeg, 128);
      Accept(AvatarImages.Jpeg(512, 0xC2), ProfileAvatarRules.Jpeg, 512);
      Accept(AvatarImages.Jpeg(128, 0xC0, app0: true), ProfileAvatarRules.Jpeg, 128);
      Accept(AvatarImages.WebpVp8(128), ProfileAvatarRules.Webp, 128);
      Accept(AvatarImages.WebpVp8L(512), ProfileAvatarRules.Webp, 512);
      Accept(AvatarImages.WebpVp8X(128), ProfileAvatarRules.Webp, 128);
      Accept(AvatarImages.WebpVp8X(512), ProfileAvatarRules.Webp, 512);
      Accept(AvatarImages.Pad(AvatarImages.Png(128), ProfileAvatarRules.MaxBytes), ProfileAvatarRules.Png, 128);
      return Task.CompletedTask;
    }

    public static Task Invalid_images_name_the_measured_problem()
    {
      Fail([], ProfileAvatarFailureKind.Empty, ProfileAvatarRules.EmptyDetail);
      Fail(new byte[ProfileAvatarRules.MaxBytes + 1], ProfileAvatarFailureKind.TooLarge, $"{ProfileAvatarRules.MaxBytes + 1} bytes");
      Fail(Encoding.ASCII.GetBytes("GIF89a"), ProfileAvatarFailureKind.Format, "GIF");
      Fail(Encoding.ASCII.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"), ProfileAvatarFailureKind.Format, "SVG");
      Fail(Encoding.ASCII.GetBytes("<html><body></body></html>"), ProfileAvatarFailureKind.Format, "HTML");
      Fail([0, 1, 2, 3], ProfileAvatarFailureKind.Format, $"not a {ProfileAvatarRules.AllowedFormatsPhrase}");
      Fail(Encoding.ASCII.GetBytes("GIF89a-named.png"), ProfileAvatarFailureKind.Format, "GIF");
      Fail([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], ProfileAvatarFailureKind.Truncated, "truncated");
      Fail([0xFF, 0xD8, 0xFF], ProfileAvatarFailureKind.Truncated, "truncated");
      Fail(AvatarImages.Png(256, 128), ProfileAvatarFailureKind.Dimensions, "256×128");
      Fail(AvatarImages.Png(64), ProfileAvatarFailureKind.Dimensions, "64×64");
      Fail(AvatarImages.Png(1024), ProfileAvatarFailureKind.Dimensions, "1024×1024");
      Fail(AvatarImages.WebpVp8(128, keyframe: false), ProfileAvatarFailureKind.Truncated, "truncated");
      return Task.CompletedTask;
    }

    public static Task Prompt_contains_every_live_constant_and_the_metadata_instruction()
    {
      string prompt = ProfileAvatarRules.BuildAgentPrompt();
      prompt.ShouldContain(ProfileAvatarRules.Png);
      prompt.ShouldContain(ProfileAvatarRules.Jpeg);
      prompt.ShouldContain(ProfileAvatarRules.Webp);
      prompt.ShouldContain($"Recommended size is {ProfileAvatarRules.RecommendedEdge}×{ProfileAvatarRules.RecommendedEdge}");
      prompt.ShouldContain(ProfileAvatarRules.MinEdge.ToString(CultureInfo.InvariantCulture));
      prompt.ShouldContain($"at most {ProfileAvatarRules.MaxEdge}");
      prompt.ShouldContain(ProfileAvatarRules.MaxBytes.ToString(CultureInfo.InvariantCulture));
      prompt.ShouldContain($"{ProfileAvatarRules.MaxBytes / 1024} KB");
      foreach (ProfileAvatarFormat profileAvatarFormat in ProfileAvatarRules.AllowedFormats)
      {
        prompt.ShouldContain($"{profileAvatarFormat.Name} ({profileAvatarFormat.ContentType})");
      }

      ProfileAvatarRules.AllowedContentTypes.ShouldBe([ProfileAvatarRules.Png, ProfileAvatarRules.Jpeg, ProfileAvatarRules.Webp]);
      ProfileAvatarRules.AllowedFormatsPhrase.ShouldBe("PNG, JPEG, or WebP");
      ProfileAvatarRules.TooLargeDetail(1).ShouldContain($"({ProfileAvatarRules.MaxBytes / 1024} KB)");
      ProfileAvatarRules.TooLargeAtLeastDetail(1).ShouldContain($"({ProfileAvatarRules.MaxBytes / 1024} KB)");
      ProfileAvatarRules.GifDetail.ShouldEndWith($"Only {ProfileAvatarRules.AllowedFormatsPhrase} is accepted.");
      ProfileAvatarRules.RequirementsSummary.ShouldStartWith($"{ProfileAvatarRules.AllowedFormatsPhrase}. ");
      prompt.ShouldContain("SVG");
      prompt.ShouldContain("EXIF");
      prompt.ShouldContain("GPS");
      ProfileAvatarUrls.ForHash("abc").ShouldBe("/api/users/current/profile/avatar?v=abc");
      ProfileAvatarRules.UploadTransportContentTypes.ShouldContain(ProfileAvatarRules.Png);
      ProfileAvatarRules.UploadTransportContentTypes.ShouldContain("image/gif");
      ProfileAvatarRules.UploadTransportContentTypes.ShouldContain("image/svg+xml");
      ProfileAvatarRules.UploadTransportContentTypes.ShouldContain("text/html");
      ProfileAvatarRules.UploadTransportContentTypes.ShouldNotContain("application/json");
      return Task.CompletedTask;
    }

    private static void Accept(byte[] bytes, string contentType, int edge)
    {
      OneOf<ProfileAvatarVerdict, ProfileAvatarFailure> inspected = ProfileAvatarValidator.Inspect(bytes);
      inspected.TryPickT0(out ProfileAvatarVerdict profileAvatarVerdict, out _).ShouldBeTrue(inspected.IsT1 ? inspected.AsT1.Detail : "");
      profileAvatarVerdict.ContentType.ShouldBe(contentType);
      profileAvatarVerdict.Width.ShouldBe(edge);
      profileAvatarVerdict.Height.ShouldBe(edge);
    }

    private static void Fail(byte[] bytes, ProfileAvatarFailureKind profileAvatarFailureKind, string detail)
    {
      OneOf<ProfileAvatarVerdict, ProfileAvatarFailure> inspected = ProfileAvatarValidator.Inspect(bytes);
      inspected.TryPickT1(out ProfileAvatarFailure profileAvatarFailure, out _).ShouldBeTrue();
      profileAvatarFailure.ProfileAvatarFailureKind.ShouldBe(profileAvatarFailureKind);
      profileAvatarFailure.Detail.ShouldContain(detail);
    }
  }

  [TestTag("Application")]
  internal class ProfileAvatarHandlers_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ProfileAvatarHandlers_Given_>();

    public static async Task Upload_get_and_delete_round_trip_the_bytes_and_the_profile_url()
    {
      var principalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      InMemoryProfileStore inMemoryProfileStore = new();
      InMemoryProfileAvatarStore inMemoryProfileAvatarStore = new();
      var principal = Principal.Create(PrincipalKind.Human, principalId);
      principal.SetDisplayName("Mira Lane");
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      await inMemoryPrincipalStore.AddPrincipalAsync(principal);
      StubPrincipal stubPrincipal = new(principalId);
      TimeWarp.Architecture.Features.Profiles.Application.UploadProfileAvatar.Handler uploadHandler = new(stubPrincipal, inMemoryProfileStore, inMemoryProfileAvatarStore, inMemoryPrincipalStore);
      TimeWarp.Architecture.Features.Profiles.Application.GetProfileAvatar.Handler getHandler = new(stubPrincipal, inMemoryProfileAvatarStore);
      TimeWarp.Architecture.Features.Profiles.Application.DeleteProfileAvatar.Handler deleteHandler = new(stubPrincipal, inMemoryProfileAvatarStore);
      TimeWarp.Architecture.Features.Profiles.Application.GetProfile.Handler profileHandler = new(stubPrincipal, inMemoryProfileStore, inMemoryProfileAvatarStore, TimeWarp.Architecture.Authorization.CallerPermissionCheckFactory.DenyingAll(stubPrincipal), inMemoryPrincipalStore);
      byte[] png = AvatarImages.Png(128);

      UploadProfileAvatar.Response uploadResponse = (await uploadHandler.Handle(
        new UploadProfileAvatar.Command { ContentStream = new MemoryStream(png) },
        CancellationToken.None)).AsT0;
      uploadResponse.HasCustomAvatar.ShouldBeTrue();
      (await inMemoryProfileStore.FindAsync(ProfileId.From(principalId.Value))).ShouldNotBeNull().DisplayName.ShouldBe("Mira Lane");
      uploadResponse.Avatar.ShouldStartWith("/api/users/current/profile/avatar?v=");
      string hash = uploadResponse.Avatar.Split('=').Last();
      hash.Length.ShouldBe(ProfileAvatarRules.HashHexLength);

      GetProfileAvatar.Response storedResponse = (await getHandler.Handle(new GetProfileAvatar.Query(), CancellationToken.None)).AsT0;
      storedResponse.ContentType.ShouldBe(ProfileAvatarRules.Png);
      storedResponse.Hash.ShouldBe(hash);
      await using MemoryStream copyMemoryStream = new();
      await storedResponse.ContentStream.CopyToAsync(copyMemoryStream);
      copyMemoryStream.ToArray().SequenceEqual(png).ShouldBeTrue();

      GetProfile.Response withAvatarResponse = (await profileHandler.Handle(new GetProfile.Query(), CancellationToken.None)).AsT0;
      withAvatarResponse.HasCustomAvatar.ShouldBeTrue();
      withAvatarResponse.Avatar.ShouldBe(uploadResponse.Avatar);

      DeleteProfileAvatar.Response removedResponse = (await deleteHandler.Handle(new DeleteProfileAvatar.Command(), CancellationToken.None)).AsT0;
      removedResponse.HasCustomAvatar.ShouldBeFalse();
      removedResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");

      SharedProblemDetails missingSharedProblemDetails = (await getHandler.Handle(new GetProfileAvatar.Query(), CancellationToken.None)).AsT1;
      missingSharedProblemDetails.Status.ShouldBe(404);

      GetProfile.Response withoutAvatarResponse = (await profileHandler.Handle(new GetProfile.Query(), CancellationToken.None)).AsT0;
      withoutAvatarResponse.HasCustomAvatar.ShouldBeFalse();
      withoutAvatarResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
    }

    public static async Task Rejected_uploads_do_not_store_a_row()
    {
      var principalId = PrincipalId.From(Guid.Parse("bbbbbbbb-bbbb-cccc-dddd-eeeeeeeeeeee"));
      InMemoryProfileAvatarStore inMemoryProfileAvatarStore = new();
      TimeWarp.Architecture.Features.Profiles.Application.UploadProfileAvatar.Handler uploadHandler = new(new StubPrincipal(principalId), new InMemoryProfileStore(), inMemoryProfileAvatarStore, new InMemoryPrincipalStore());

      SharedProblemDetails gifSharedProblemDetails = (await uploadHandler.Handle(
        new UploadProfileAvatar.Command { ContentStream = new MemoryStream(Encoding.ASCII.GetBytes("GIF89a")) },
        CancellationToken.None)).AsT1;
      gifSharedProblemDetails.Status.ShouldBe(400);
      gifSharedProblemDetails.Detail!.ShouldContain("GIF");

      SharedProblemDetails exactSharedProblemDetails = (await uploadHandler.Handle(
        new UploadProfileAvatar.Command { ContentStream = new MemoryStream(new byte[ProfileAvatarRules.MaxBytes + 1]) },
        CancellationToken.None)).AsT1;
      exactSharedProblemDetails.Status.ShouldBe(413);
      exactSharedProblemDetails.Detail!.ShouldContain($"{ProfileAvatarRules.MaxBytes + 1} bytes");
      exactSharedProblemDetails.Detail!.ShouldNotContain("at least");

      byte[] bigger = new byte[ProfileAvatarRules.MaxBytes + 2];
      SharedProblemDetails overSharedProblemDetails = (await uploadHandler.Handle(
        new UploadProfileAvatar.Command { ContentStream = new MemoryStream(bigger) },
        CancellationToken.None)).AsT1;
      overSharedProblemDetails.Status.ShouldBe(413);
      overSharedProblemDetails.Detail!.ShouldContain("at least");

      (await inMemoryProfileAvatarStore.GetHashAsync(ProfileId.From(principalId.Value))).ShouldBeNull();

      TimeWarp.Architecture.Features.Profiles.Application.UploadProfileAvatar.Handler anonymousHandler = new(new StubPrincipal(null), new InMemoryProfileStore(), inMemoryProfileAvatarStore, new InMemoryPrincipalStore());
      SharedProblemDetails unsignedSharedProblemDetails = (await anonymousHandler.Handle(
        new UploadProfileAvatar.Command { ContentStream = new MemoryStream(AvatarImages.Png(128)) },
        CancellationToken.None)).AsT1;
      unsignedSharedProblemDetails.Status.ShouldBe(401);
    }

    private sealed class StubPrincipal : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId? PrincipalId;

      public StubPrincipal(PrincipalId? principalId)
      {
        PrincipalId = principalId;
      }

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PrincipalId);
    }
  }

  internal static class AvatarImages
  {
    public static byte[] Png(int width, int height = 0)
    {
      if (height == 0)
      {
        height = width;
      }

      byte[] png = new byte[24];
      png[0] = 0x89;
      png[1] = 0x50;
      png[2] = 0x4E;
      png[3] = 0x47;
      png[4] = 0x0D;
      png[5] = 0x0A;
      png[6] = 0x1A;
      png[7] = 0x0A;
      BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(8), 13);
      png[12] = (byte)'I';
      png[13] = (byte)'H';
      png[14] = (byte)'D';
      png[15] = (byte)'R';
      BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(16), (uint)width);
      BinaryPrimitives.WriteUInt32BigEndian(png.AsSpan(20), (uint)height);
      return png;
    }

    public static byte[] Jpeg(int edge, byte sof, bool app0 = false)
    {
      List<byte> bytes = [0xFF, 0xD8];
      if (app0)
      {
        bytes.AddRange([0xFF, 0xE0, 0x00, 0x04, 0x00, 0x00]);
      }

      bytes.AddRange([0xFF, sof, 0x00, 0x07, 0x08, (byte)(edge >> 8), (byte)edge, (byte)(edge >> 8), (byte)edge]);
      return [.. bytes];
    }

    public static byte[] WebpVp8X(int edge) =>
      Webp("VP8X"u8, Vp8X(edge));

    public static byte[] WebpVp8L(int edge)
    {
      uint bits = (uint)(edge - 1) | ((uint)(edge - 1) << 14);
      byte[] payload = new byte[5];
      payload[0] = 0x2F;
      BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1), bits);
      return Webp("VP8L"u8, payload);
    }

    public static byte[] WebpVp8(int edge, bool keyframe = true)
    {
      byte[] payload = new byte[10];
      payload[0] = keyframe ? (byte)0 : (byte)1;
      payload[3] = 0x9D;
      payload[4] = 0x01;
      payload[5] = 0x2A;
      BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(6), (ushort)edge);
      BinaryPrimitives.WriteUInt16LittleEndian(payload.AsSpan(8), (ushort)edge);
      return Webp("VP8 "u8, payload);
    }

    public static byte[] Pad(byte[] image, int length)
    {
      byte[] padded = new byte[length];
      image.CopyTo(padded, 0);
      return padded;
    }

    private static byte[] Vp8X(int edge)
    {
      int minus = edge - 1;
      byte[] payload = new byte[10];
      payload[4] = (byte)minus;
      payload[5] = (byte)(minus >> 8);
      payload[6] = (byte)(minus >> 16);
      payload[7] = (byte)minus;
      payload[8] = (byte)(minus >> 8);
      payload[9] = (byte)(minus >> 16);
      return payload;
    }

    private static byte[] Webp(ReadOnlySpan<byte> tag, byte[] payload)
    {
      int pad = (payload.Length & 1) == 1 ? 1 : 0;
      int riffSize = 4 + 8 + payload.Length + pad;
      byte[] file = new byte[8 + riffSize];
      "RIFF"u8.CopyTo(file);
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), (uint)riffSize);
      "WEBP"u8.CopyTo(file.AsSpan(8));
      tag.CopyTo(file.AsSpan(12));
      BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(16), (uint)payload.Length);
      payload.CopyTo(file.AsSpan(20));
      return file;
    }
  }
}
