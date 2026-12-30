#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:include ../../../platform/authorization/caller-permission-check-fakes-tests.cs
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: GetProfile contract + store + handler coverage (tasks 148/149).
#endregion

#region Design
// Co-located Jaribu tests for GetProfile: contract round-trip, mock factory, in-memory
// store, create-if-missing, and deterministic local Multiavatar.
// Aggregator safety: under JARIBU_MULTI the compilation references the full host closure including
// Web.Spa, whose Profile.razor component is ALSO TimeWarp.Architecture.Features.Profiles.Profile —
// and namespace members beat usings, so an unqualified "Profile" flips to the component there (and
// aliasing the same name trips CS0576). DomainProfile pins the domain entity unambiguously in both
// compile modes.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Profiles
{

  using System;
  using System.Reflection;
  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Authorization;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Profiles.GetProfile;
  using ProfileHandler = TimeWarp.Architecture.Features.Profiles.Application.GetProfile.Handler;
  using DomainProfile = TimeWarp.Architecture.Features.Profiles.Domain.Profile;

  [TestTag("Contracts")]
  internal class GetProfileResponse_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetProfileResponse_Given_>();

    public static Task ValidResponse_Should_RoundTripThroughJson()
    {
      Response response = new Response(
        displayName: "Ada",
        email: "ada@example.com",
        language: "en-US",
        region: "US",
        theme: "system",
        notifications: true,
        avatar: "data:image/svg+xml;base64,abc");

      string json = JsonSerializer.Serialize(response, ContractSerializationDefaults.JsonSerializerOptions);
      Response? parsedResponse = JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedResponse.ShouldNotBeNull();
      parsedResponse.DisplayName.ShouldBe("Ada");
      parsedResponse.Email.ShouldBe("ada@example.com");
      parsedResponse.Language.ShouldBe("en-US");
      parsedResponse.Region.ShouldBe("US");
      parsedResponse.Theme.ShouldBe("system");
      parsedResponse.Notifications.ShouldBeTrue();
      parsedResponse.Avatar.ShouldBe("data:image/svg+xml;base64,abc");
      parsedResponse.HasCustomAvatar.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task MockFactory_Should_ReturnDefaults()
    {
      Response response = GetMockResponseFactory()(new Query());
      response.DisplayName.ShouldBe("alias");
      response.Email.ShouldBeNull();
      response.Language.ShouldBe("en-US");
      response.Region.ShouldBe("US");
      response.Theme.ShouldBe("system");
      response.Notifications.ShouldBeFalse();
      response.Avatar.ShouldNotBeNullOrEmpty();
      response.HasCustomAvatar.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task EmptyAliasJson_Should_ThrowDuringDeserialization()
    {
      const string json =
        """{"displayName":"","email":null,"language":"en-US","region":"US","theme":"system","notifications":false,"avatar":"x"}""";

      Should.Throw<Exception>(() =>
        JsonSerializer.Deserialize<Response>(json, ContractSerializationDefaults.JsonSerializerOptions));
      return Task.CompletedTask;
    }

    public static Task Clone_Should_KeepAvatar_And_NotShareTheInstance()
    {
      Response response = new(
        displayName: "Ada",
        email: "ada@example.com",
        language: "en-US",
        region: "US",
        theme: "system",
        notifications: true,
        avatar: "data:image/svg");

      Response cloneResponse = (Response)((System.ICloneable)response).Clone();
      cloneResponse.Avatar.ShouldBe("data:image/svg");
      cloneResponse.HasCustomAvatar.ShouldBeFalse();
      cloneResponse.DisplayName.ShouldBe("Ada");
      cloneResponse.Email.ShouldBe("ada@example.com");
      cloneResponse.DisplayName = "Bea";
      response.DisplayName.ShouldBe("Ada");

      UpdateProfile.Command command = UpdateProfile.Command.From(response);
      command.DisplayName.ShouldBe("Ada");
      command.Language.ShouldBe("en-US");
      command.Notifications.ShouldBeTrue();
      return Task.CompletedTask;
    }
  }

  [TestTag("Store")]
  internal class InMemoryProfileStore_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<InMemoryProfileStore_Given_>();

    public static async Task Find_missing_Should_ReturnNull()
    {
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      DomainProfile? foundProfile = await inMemoryProfileStore.FindAsync(ProfileId.From(Guid.NewGuid()));
      foundProfile.ShouldBeNull();
    }

    public static async Task Add_then_Find_Should_ReturnSameId()
    {
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      ProfileId profileId = ProfileId.From(Guid.Parse("11111111-2222-3333-4444-555555555555"));
      DomainProfile profile = DomainProfile.Create(profileId, "Member", "en-US", "US", "system");

      await inMemoryProfileStore.AddAsync(profile);
      DomainProfile? foundProfile = await inMemoryProfileStore.FindAsync(profileId);

      foundProfile.ShouldNotBeNull();
      foundProfile.Id.ShouldBe(profileId);
      foundProfile.DisplayName.ShouldBe("Member");
    }

    public static async Task Add_duplicate_Should_Throw()
    {
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      ProfileId profileId = ProfileId.From(Guid.NewGuid());
      await inMemoryProfileStore.AddAsync(DomainProfile.Create(profileId, "A", "en-US", "US", "system"));

      await Should.ThrowAsync<InvalidOperationException>(async () =>
        await inMemoryProfileStore.AddAsync(DomainProfile.Create(profileId, "B", "en-US", "US", "system")));
    }
  }

  [TestTag("Application")]
  internal class ProfileDirectory_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ProfileDirectory_Given_>();

    public static async Task StoreFindMany_Should_ReturnOnlyExistingIds()
    {
      InMemoryProfileStore inMemoryProfileStore = new();
      ProfileId adaProfileId = ProfileId.From(Guid.NewGuid());
      ProfileId graceProfileId = ProfileId.From(Guid.NewGuid());
      await inMemoryProfileStore.AddAsync(DomainProfile.Create(adaProfileId, "Ada", "en-US", "US", "system"));
      await inMemoryProfileStore.AddAsync(DomainProfile.Create(graceProfileId, "Grace", "en-US", "US", "system"));

      IReadOnlyList<DomainProfile> found = await inMemoryProfileStore.FindManyAsync([adaProfileId, ProfileId.From(Guid.NewGuid()), adaProfileId]);

      found.Select(profile => profile.Id).ShouldBe([adaProfileId]);
      (await inMemoryProfileStore.FindManyAsync([])).ShouldBeEmpty();
    }

    public static async Task Directory_Should_MapEntriesAndIgnoreEmptyAndMissingIds()
    {
      InMemoryProfileStore inMemoryProfileStore = new();
      PrincipalId principalId = PrincipalId.New();
      DomainProfile profile = DomainProfile.Create(ProfileId.From(principalId.Value), "Ada", "en-GB", "GB", "dark");
      profile.SetEmail("ada@example.com");
      profile.EnableNotifications();
      await inMemoryProfileStore.AddAsync(profile);
      ProfileDirectory profileDirectory = new(inMemoryProfileStore);

      IReadOnlyDictionary<PrincipalId, ProfileDirectoryEntry> entries =
        await profileDirectory.FindManyAsync([principalId, default, PrincipalId.New()]);

      entries.Count.ShouldBe(1);
      ProfileDirectoryEntry profileDirectoryEntry = entries[principalId];
      profileDirectoryEntry.PrincipalId.ShouldBe(principalId);
      profileDirectoryEntry.DisplayName.ShouldBe("Ada");
      profileDirectoryEntry.Email.ShouldBe("ada@example.com");
      profileDirectoryEntry.Language.ShouldBe("en-GB");
      profileDirectoryEntry.Region.ShouldBe("GB");
      profileDirectoryEntry.Theme.ShouldBe("dark");
      profileDirectoryEntry.Notifications.ShouldBeTrue();
      (await profileDirectory.FindManyAsync([default])).ShouldBeEmpty();
    }
  }

  [TestTag("Handler")]
  internal class GetProfileHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<GetProfileHandler_Given_>();

    public static Task GeneratedNames_Should_PinEveryWordAndItsPosition()
    {
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000001"))).ShouldBe("Purple Rabbit 8496");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000000a"))).ShouldBe("Coral Eagle 7857");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000000f"))).ShouldBe("Blue Dolphin 7335");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000003c"))).ShouldBe("Jade Heron 9512");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000005a"))).ShouldBe("Red Toucan 4144");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000069"))).ShouldBe("Silver Tiger 1682");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000089"))).ShouldBe("Indigo Gecko 5614");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-0000000000ec"))).ShouldBe("Mint Owl 4508");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-0000000000f4"))).ShouldBe("Lilac Otter 6995");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000133"))).ShouldBe("Olive Panda 1605");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000013b"))).ShouldBe("Violet Turtle 9199");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000014e"))).ShouldBe("Lemon Koala 3253");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000193"))).ShouldBe("Green Zebra 8745");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-00000000019a"))).ShouldBe("Orange Penguin 1738");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000203"))).ShouldBe("Gold Falcon 2265");
      ProfilePreferenceDefaults.Generate(PrincipalId.From(Guid.Parse("00000000-0000-0000-0000-000000000316"))).ShouldBe("Amber Badger 4410");
      return Task.CompletedTask;
    }

    public static async Task Names_Should_UseRegisteredNameAndKeepChosenMemberAcrossMerge()
    {
      var sourcePrincipalId = PrincipalId.New();
      var targetPrincipalId = PrincipalId.New();
      InMemoryProfileStore inMemoryProfileStore = new();
      DomainProfile sourceProfile = ProfilePreferenceDefaults.Create(ProfileId.From(sourcePrincipalId.Value), "  Grace  ");
      sourceProfile.DisplayName.ShouldBe("Grace");
      sourceProfile.Rename("Member");
      await inMemoryProfileStore.AddAsync(sourceProfile);
      await inMemoryProfileStore.AddAsync(ProfilePreferenceDefaults.Create(ProfileId.From(targetPrincipalId.Value)));
      ProfileMergeStep profileMergeStep = new(inMemoryProfileStore, new InMemoryProfileAvatarStore(), new InMemoryPrincipalStore());
      await profileMergeStep.ApplyAsync(new MergeRequest("names", sourcePrincipalId, targetPrincipalId, CredentialId.New(), DateTimeOffset.UtcNow), default);
      (await inMemoryProfileStore.FindAsync(ProfileId.From(targetPrincipalId.Value))).ShouldNotBeNull().DisplayName.ShouldBe("Member");
    }

    public static async Task GeneratedSource_Should_NeverNameTheSurvivor()
    {
      var sourcePrincipalId = PrincipalId.New();
      var targetPrincipalId = PrincipalId.From(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"));
      InMemoryProfileStore inMemoryProfileStore = new();
      await inMemoryProfileStore.AddAsync(ProfilePreferenceDefaults.Create(ProfileId.From(sourcePrincipalId.Value)));
      ProfileMergeStep profileMergeStep = new(inMemoryProfileStore, new InMemoryProfileAvatarStore(), new InMemoryPrincipalStore());
      await profileMergeStep.ApplyAsync(new MergeRequest("names", sourcePrincipalId, targetPrincipalId, CredentialId.New(), DateTimeOffset.UtcNow), default);
      (await inMemoryProfileStore.FindAsync(ProfileId.From(targetPrincipalId.Value))).ShouldNotBeNull().DisplayName.ShouldBe("Lilac Panda 7778");
    }

    public static async Task RegisteredName_Should_SeedProfileOnFirstRead()
    {
      Principal principal = Principal.Create(PrincipalKind.Human);
      principal.SetDisplayName("Mira Lane");
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      await inMemoryPrincipalStore.AddPrincipalAsync(principal);
      InMemoryProfileStore inMemoryProfileStore = new();
      StubCurrentPrincipalAccessor stubCurrentPrincipalAccessor = new(principal.Id);
      ProfileHandler handler = new(stubCurrentPrincipalAccessor, inMemoryProfileStore, new InMemoryProfileAvatarStore(),
        CallerPermissionCheckFactory.DenyingAll(stubCurrentPrincipalAccessor), inMemoryPrincipalStore);

      (await handler.Handle(new Query(), default)).AsT0.DisplayName.ShouldBe("Mira Lane");
      (await inMemoryProfileStore.FindAsync(ProfileId.From(principal.Id.Value))).ShouldNotBeNull()
        .ProfileNameSource.ShouldBe(ProfileNameSource.Registered);
    }

    public static async Task UnopenedSource_Should_ContributeRegisteredNameToMerge()
    {
      Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
      sourcePrincipal.SetDisplayName("Mira Lane");
      Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
      InMemoryPrincipalStore inMemoryPrincipalStore = new();
      await inMemoryPrincipalStore.AddPrincipalAsync(sourcePrincipal);
      await inMemoryPrincipalStore.AddPrincipalAsync(targetPrincipal);
      InMemoryProfileStore inMemoryProfileStore = new();
      ProfileMergeStep profileMergeStep = new(inMemoryProfileStore, new InMemoryProfileAvatarStore(), inMemoryPrincipalStore);
      await profileMergeStep.ApplyAsync(new MergeRequest("names", sourcePrincipal.Id, targetPrincipal.Id, CredentialId.New(), DateTimeOffset.UtcNow), default);
      DomainProfile targetProfile = (await inMemoryProfileStore.FindAsync(ProfileId.From(targetPrincipal.Id.Value))).ShouldNotBeNull();
      targetProfile.DisplayName.ShouldBe("Mira Lane");
      targetProfile.ProfileNameSource.ShouldBe(ProfileNameSource.Registered);
    }

    public static async Task Anonymous_Should_ReturnMock()
    {
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      ProfileHandler handler = CreateHandler(principalId: null, inMemoryProfileStore);

      OneOf<Response, SharedProblemDetails> result =
        await handler.Handle(new Query(), CancellationToken.None);

      Response response = result.Match(
        response => response,
        _ => throw new InvalidOperationException("Expected Response"));

      response.DisplayName.ShouldBe("alias");
      response.Language.ShouldBe("en-US");
      response.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
      response.Avatar.Length.ShouldBeGreaterThan(500);
    }

    public static async Task Delegated_with_profile_read_grant_Should_ReturnTheHumansProfile()
    {
      var subjectPrincipalId = PrincipalId.From(Guid.Parse("cccccccc-dddd-eeee-ffff-aaaaaaaaaaaa"));
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      await inMemoryProfileStore.AddAsync(DomainProfile.Create(ProfileId.From(subjectPrincipalId.Value), "Grace", "fr-FR", "FR", "dark"));
      ProfileHandler handler = CreateDelegatedHandler(subjectPrincipalId, inMemoryProfileStore, PermissionIds.ProfileRead);

      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), CancellationToken.None);

      result.IsT0.ShouldBeTrue("A delegated caller with profile.read in its grant reads its human's profile.");
      result.AsT0.DisplayName.ShouldBe("Grace");
    }

    public static async Task Delegated_without_profile_read_grant_Should_BeForbidden()
    {
      var subjectPrincipalId = PrincipalId.From(Guid.Parse("dddddddd-eeee-ffff-aaaa-bbbbbbbbbbbb"));
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      await inMemoryProfileStore.AddAsync(DomainProfile.Create(ProfileId.From(subjectPrincipalId.Value), "Grace", "fr-FR", "FR", "dark"));
      ProfileHandler handler = CreateDelegatedHandler(subjectPrincipalId, inMemoryProfileStore, PermissionIds.ProfileWrite);

      OneOf<Response, SharedProblemDetails> result = await handler.Handle(new Query(), CancellationToken.None);

      result.IsT1.ShouldBeTrue("A grant without profile.read must not read the profile, nor fall back to the demo profile.");
      result.AsT1.Status.ShouldBe(403);
    }

    public static async Task Authenticated_missing_profile_Should_CreateDefaults()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      ProfileHandler handler = CreateHandler(principalId, inMemoryProfileStore);

      OneOf<Response, SharedProblemDetails> result =
        await handler.Handle(new Query(), CancellationToken.None);

      Response response = result.Match(
        response => response,
        _ => throw new InvalidOperationException("Expected Response"));

      response.DisplayName.ShouldBe("Lemon Falcon 4491");
      response.Email.ShouldBeNull();
      response.Language.ShouldBe("en-US");
      response.Region.ShouldBe("US");
      response.Theme.ShouldBe("system");
      response.Notifications.ShouldBeFalse();
      response.Avatar.ShouldNotBeNullOrEmpty();
      response.Avatar.ShouldStartWith("data:image/svg+xml;base64,");

      DomainProfile? storedProfile = await inMemoryProfileStore.FindAsync(ProfileId.From(principalId.Value));
      storedProfile.ShouldNotBeNull();
      storedProfile.DisplayName.ShouldBe("Lemon Falcon 4491");
      storedProfile.Id.ShouldBe(ProfileId.From(principalId.Value));
    }

    public static async Task Authenticated_existing_profile_Should_ReturnStoredFields()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"));
      ProfileId profileId = ProfileId.From(principalId.Value);
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      DomainProfile seededProfile = DomainProfile.Create(profileId, "Grace", "fr-FR", "FR", "dark");
      seededProfile.SetEmail("grace@example.com");
      seededProfile.EnableNotifications();
      await inMemoryProfileStore.AddAsync(seededProfile);

      ProfileHandler handler = CreateHandler(principalId, inMemoryProfileStore);
      Response response = (await handler.Handle(new Query(), CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected Response"));

      response.DisplayName.ShouldBe("Grace");
      response.Email.ShouldBe("grace@example.com");
      response.Language.ShouldBe("fr-FR");
      response.Region.ShouldBe("FR");
      response.Theme.ShouldBe("dark");
      response.Notifications.ShouldBeTrue();
    }

    public static async Task Stored_blank_preferences_Should_ReturnResponseDefaults()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("dddddddd-eeee-ffff-0000-111111111111"));
      ProfileId profileId = ProfileId.From(principalId.Value);
      InMemoryProfileStore inMemoryProfileStore = new();
      DomainProfile seededProfile = DomainProfile.Create(profileId, "Ada", "fr-FR", "FR", "dark");
      SetPreference(seededProfile, nameof(DomainProfile.Language), null);
      SetPreference(seededProfile, nameof(DomainProfile.Region), "  ");
      SetPreference(seededProfile, nameof(DomainProfile.Theme), "");
      await inMemoryProfileStore.AddAsync(seededProfile);

      ProfileHandler handler = CreateHandler(principalId, inMemoryProfileStore);
      Response response = (await handler.Handle(new Query(), CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected Response"));

      response.DisplayName.ShouldBe("Ada");
      response.Language.ShouldBe("en-US");
      response.Region.ShouldBe("US");
      response.Theme.ShouldBe("system");

      DomainProfile? storedProfile = await inMemoryProfileStore.FindAsync(profileId);
      storedProfile.ShouldNotBeNull();
      storedProfile.Language.ShouldBeNull();
      storedProfile.Region.ShouldBe("  ");
      storedProfile.Theme.ShouldBe("");
    }

    public static async Task Avatar_same_principalId_Should_Be_Deterministic()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("cccccccc-dddd-eeee-ffff-000000000001"));
      InMemoryProfileStore inMemoryProfileStore = new InMemoryProfileStore();
      ProfileHandler handler = CreateHandler(principalId, inMemoryProfileStore);

      Response firstResponse = (await handler.Handle(new Query(), CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected Response"));
      Response secondResponse = (await handler.Handle(new Query(), CancellationToken.None))
        .Match(response => response, _ => throw new InvalidOperationException("Expected Response"));

      firstResponse.Avatar.ShouldStartWith("data:image/svg+xml;base64,");
      firstResponse.Avatar.ShouldBe(secondResponse.Avatar);
      firstResponse.Avatar.Length.ShouldBeGreaterThan(200);
    }

    private static void SetPreference(DomainProfile profile, string name, string? value)
    {
      PropertyInfo propertyInfo = typeof(DomainProfile).GetProperty(name)
        ?? throw new InvalidOperationException($"Profile.{name} was not found.");
      propertyInfo.SetValue(profile, value);
    }

    private static ProfileHandler CreateHandler(PrincipalId? principalId, IProfileStore profileStore)
    {
      StubCurrentPrincipalAccessor stubCurrentPrincipalAccessor = new(principalId);
      return new ProfileHandler(
        stubCurrentPrincipalAccessor,
        profileStore,
        new InMemoryProfileAvatarStore(),
        CallerPermissionCheckFactory.DenyingAll(stubCurrentPrincipalAccessor), new InMemoryPrincipalStore());
    }

    private static ProfileHandler CreateDelegatedHandler(
      PrincipalId subjectPrincipalId,
      IProfileStore profileStore,
      params string[] grantedPermissionIds)
    {
      var actorPrincipalId = PrincipalId.New();
      var fixedAgentDelegationSource = FixedAgentDelegationSource.Granting(actorPrincipalId, subjectPrincipalId, grantedPermissionIds);
      var fixedCallerAccessor = FixedCallerAccessor.Delegated(subjectPrincipalId, actorPrincipalId, fixedAgentDelegationSource.DelegationId);
      HumanPermissionGrants humanPermissionGrants = new HumanPermissionGrants()
        .Grant(subjectPrincipalId, PermissionIds.ProfileRead, PermissionIds.ProfileWrite);
      return new ProfileHandler(
        fixedCallerAccessor,
        profileStore,
        new InMemoryProfileAvatarStore(),
        CallerPermissionCheckFactory.Create(fixedCallerAccessor, humanPermissionGrants, NoHeldAgentScopes.SharedNoHeldAgentScopes, fixedAgentDelegationSource), new InMemoryPrincipalStore());
    }

    private sealed class StubCurrentPrincipalAccessor : ICurrentPrincipalAccessor
    {
      private readonly PrincipalId? PrincipalId;

      public StubCurrentPrincipalAccessor(PrincipalId? principalId) => PrincipalId = principalId;

      public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PrincipalId);
    }
  }

}
