#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;CA2000;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: UpdateProfile contract + handler coverage (task 205 progressive profile).
#endregion

#region Design
// Co-located Jaribu tests for UpdateProfile: contract round-trip, validator rejection,
// create-if-missing, and named mutations. Never a register/session gate.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Profiles
{

  using System;
  using System.Collections.Generic;
  using System.Linq;
  using System.Text.Json;
  using System.Threading;
  using System.Threading.Tasks;
  using FluentValidation.Results;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Architecture.Features.Profiles.Domain;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;
  using static TimeWarp.Architecture.Features.Profiles.UpdateProfile;
  using UpdateHandler = TimeWarp.Architecture.Features.Profiles.Application.UpdateProfile.Handler;
  using DomainProfile = TimeWarp.Architecture.Features.Profiles.Domain.Profile;

  [TestTag("Contracts")]
  internal class UpdateProfileCommand_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateProfileCommand_Given_>();

    public static Task ValidCommand_Should_RoundTripThroughJson()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Email = "ada@example.com",
        Language = "en-US",
        Region = "US",
        Theme = "dark",
        Notifications = true
      };

      string json = JsonSerializer.Serialize(command, ContractSerializationDefaults.JsonSerializerOptions);
      Command? parsedCommand = JsonSerializer.Deserialize<Command>(json, ContractSerializationDefaults.JsonSerializerOptions);

      parsedCommand.ShouldNotBeNull();
      parsedCommand.DisplayName.ShouldBe("Ada");
      parsedCommand.Email.ShouldBe("ada@example.com");
      parsedCommand.Language.ShouldBe("en-US");
      parsedCommand.Region.ShouldBe("US");
      parsedCommand.Theme.ShouldBe("dark");
      parsedCommand.Notifications.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task EmptyAlias_Should_PassValidation()
    {
      Command command = new()
      {
        DisplayName = "",
        Language = "en-US",
        Region = "US",
        Theme = "system"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task InvalidEmail_Should_FailValidation()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Email = "not-an-email",
        Language = "en-US",
        Region = "US",
        Theme = "system"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task MissingEmail_Should_PassValidation()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Email = null,
        Language = "en-US",
        Region = "US",
        Theme = "system"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task LanguageWithTrailingJunk_Should_FailValidation()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Language = "en-US asdfasdf",
        Region = "US",
        Theme = "system"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => RejectsField(validationFailure, nameof(Command.Language)));
      return Task.CompletedTask;
    }

    public static Task RegionWithTrailingJunk_Should_FailValidation()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Language = "en-US",
        Region = "US asdf",
        Theme = "system"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => RejectsField(validationFailure, nameof(Command.Region)));
      return Task.CompletedTask;
    }

    public static Task UnknownTheme_Should_FailValidation()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Language = "en-US",
        Region = "US",
        Theme = "neon"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeFalse();
      validationResult.Errors.ShouldContain(validationFailure => RejectsField(validationFailure, nameof(Command.Theme)));
      return Task.CompletedTask;
    }

    static bool RejectsField(ValidationFailure errorValidationFailure, string fieldName) =>
      string.Equals(errorValidationFailure.PropertyName, fieldName, StringComparison.Ordinal);

    public static Task CatalogDefaults_Should_PassValidation()
    {
      Command command = new()
      {
        DisplayName = "Ada",
        Language = "en-US",
        Region = "US",
        Theme = "system"
      };

      ValidationResult validationResult = new Validator().Validate(command);
      validationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task ThaiLanguageAndIndependentRegion_Should_PassValidation()
    {
      ProfileCatalog.Languages.ShouldContain(entry => entry.Code == "th-TH");
      ProfileCatalog.Regions.ShouldContain(entry => entry.Code == "TH");
      ProfileCatalog.Languages.Count.ShouldBeGreaterThan(15);
      ProfileCatalog.Regions.Count.ShouldBeGreaterThan(27);

      ValidationResult thaiLanguageValidationResult = new Validator().Validate(new Command
      {
        DisplayName = "Ada",
        Language = "th-TH",
        Region = "US",
        Theme = "system"
      });
      thaiLanguageValidationResult.IsValid.ShouldBeTrue();

      ValidationResult thaiRegionValidationResult = new Validator().Validate(new Command
      {
        DisplayName = "Ada",
        Language = "en-US",
        Region = "TH",
        Theme = "system"
      });
      thaiRegionValidationResult.IsValid.ShouldBeTrue();

      ValidationResult bothValidationResult = new Validator().Validate(new Command
      {
        DisplayName = "Ada",
        Language = "th-TH",
        Region = "TH",
        Theme = "system"
      });
      bothValidationResult.IsValid.ShouldBeTrue();
      return Task.CompletedTask;
    }

    public static Task MatchingCatalogCode_Should_ReturnCatalogLabel()
    {
      ProfileCatalog.LanguageCodes.ShouldContain("en-US");
      ProfileCatalog.LanguageCodes.ShouldContain("th-TH");
      ProfileCatalog.RegionCodes.ShouldContain("US");
      ProfileCatalog.RegionCodes.ShouldContain("TH");

      ProfileCatalog.LabelFor(ProfileCatalog.Languages, "en-US").ShouldBe("English (United States)");
      ProfileCatalog.LabelFor(ProfileCatalog.Languages, "th-TH").ShouldBe("Thai (Thailand)");
      ProfileCatalog.LabelFor(ProfileCatalog.Regions, "US").ShouldBe("United States");
      ProfileCatalog.LabelFor(ProfileCatalog.Regions, "TH").ShouldBe("Thailand");

      IReadOnlyList<ProfileCatalog.Entry> language = ProfileCatalog.Matching(ProfileCatalog.Languages, "en-US");
      language.Count.ShouldBe(1);
      language[0].ShouldBe(ProfileCatalog.Languages.Single(entry => entry.Code == "en-US"));

      IReadOnlyList<ProfileCatalog.Entry> region = ProfileCatalog.Matching(ProfileCatalog.Regions, "TH");
      region.Count.ShouldBe(1);
      region[0].Label.ShouldBe("Thailand");

      ProfileCatalog.Matching(ProfileCatalog.Languages, "en-US asdfasdf").ShouldBeEmpty();
      ProfileCatalog.LabelFor(ProfileCatalog.Languages, "en-US asdfasdf").ShouldBe("en-US asdfasdf");
      ProfileCatalog.Matching(ProfileCatalog.Languages, "").ShouldBeEmpty();
      return Task.CompletedTask;
    }

    public static Task CatalogEntries_Should_BeAcceptedByDomain()
    {
      foreach (ProfileCatalog.Entry entry in ProfileCatalog.Languages)
      {
        DomainProfile.Create("Ada", entry.Code, "US", "system").Language.ShouldBe(entry.Code);
      }

      foreach (ProfileCatalog.Entry entry in ProfileCatalog.Regions)
      {
        DomainProfile.Create("Ada", "en-US", entry.Code, "system").Region.ShouldBe(entry.Code);
      }

      foreach (ProfileCatalog.Entry entry in ProfileCatalog.Themes)
      {
        DomainProfile.Create("Ada", "en-US", "US", entry.Code).Theme.ShouldBe(entry.Code);
      }

      return Task.CompletedTask;
    }
  }

  [TestTag("Handler")]
  internal class UpdateProfileHandler_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<UpdateProfileHandler_Given_>();

    public static async Task Anonymous_Should_Return401()
    {
      InMemoryProfileStore inMemoryProfileStore = new();
      UpdateHandler handler = CreateHandler(principalId: null, inMemoryProfileStore);

      OneOf<Response, SharedProblemDetails> result =
        await handler.Handle(ValidCommand(), CancellationToken.None);

      SharedProblemDetails sharedProblemDetails = result.Match(
        _ => throw new InvalidOperationException("Expected problem"),
        sharedProblemDetails => sharedProblemDetails);

      sharedProblemDetails.Status.ShouldBe(401);
    }

    public static async Task Authenticated_missing_profile_Should_CreateAndPersist()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"));
      InMemoryProfileStore inMemoryProfileStore = new();
      UpdateHandler handler = CreateHandler(principalId, inMemoryProfileStore);

      OneOf<Response, SharedProblemDetails> result =
        await handler.Handle(ValidCommand(), CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      DomainProfile? storedProfile = await inMemoryProfileStore.FindAsync(ProfileId.From(principalId.Value));
      storedProfile.ShouldNotBeNull();
      storedProfile.DisplayName.ShouldBe("Ada");
      storedProfile.Email.ShouldBe("ada@example.com");
      storedProfile.Language.ShouldBe("en-US");
      storedProfile.Theme.ShouldBe("dark");
      storedProfile.Notifications.ShouldBeTrue();
    }

    public static async Task Authenticated_existing_profile_Should_Mutate()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"));
      ProfileId profileId = ProfileId.From(principalId.Value);
      InMemoryProfileStore inMemoryProfileStore = new();
      await inMemoryProfileStore.AddAsync(DomainProfile.Create(profileId, "Member", "en-US", "US", "system"));

      UpdateHandler handler = CreateHandler(principalId, inMemoryProfileStore);
      (await handler.Handle(ValidCommand(), CancellationToken.None)).IsT0.ShouldBeTrue();

      DomainProfile? storedProfile = await inMemoryProfileStore.FindAsync(profileId);
      storedProfile.ShouldNotBeNull();
      storedProfile.DisplayName.ShouldBe("Ada");
      storedProfile.Email.ShouldBe("ada@example.com");
      storedProfile.Theme.ShouldBe("dark");
    }

    public static async Task Authenticated_thai_language_and_region_Should_Persist()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("dddddddd-eeee-ffff-0000-111111111111"));
      InMemoryProfileStore inMemoryProfileStore = new();
      UpdateHandler handler = CreateHandler(principalId, inMemoryProfileStore);

      Command command = ValidCommand();
      command.Language = "th-TH";
      command.Region = "TH";

      OneOf<Response, SharedProblemDetails> result =
        await handler.Handle(command, CancellationToken.None);

      result.IsT0.ShouldBeTrue();
      DomainProfile? storedProfile = await inMemoryProfileStore.FindAsync(ProfileId.From(principalId.Value));
      storedProfile.ShouldNotBeNull();
      storedProfile.Language.ShouldBe("th-TH");
      storedProfile.Region.ShouldBe("TH");
    }

    public static async Task Clearing_name_Should_RestoreGeneratedName()
    {
      PrincipalId principalId = PrincipalId.New();
      InMemoryProfileStore inMemoryProfileStore = new();
      UpdateHandler handler = CreateHandler(principalId, inMemoryProfileStore);
      Command command = ValidCommand();
      await handler.Handle(command, default);
      command.DisplayName = " ";
      (await handler.Handle(command, default)).AsT0.DisplayName.ShouldBe(ProfilePreferenceDefaults.Generate(principalId));
      (await inMemoryProfileStore.FindAsync(ProfileId.From(principalId.Value))).ShouldNotBeNull().ProfileNameSource.ShouldBe(ProfileNameSource.Generated);
    }

    public static async Task Clearing_email_Should_SetNull()
    {
      PrincipalId principalId = PrincipalId.From(Guid.Parse("cccccccc-dddd-eeee-ffff-000000000001"));
      ProfileId profileId = ProfileId.From(principalId.Value);
      InMemoryProfileStore inMemoryProfileStore = new();
      DomainProfile seededProfile = DomainProfile.Create(profileId, "Ada", "en-US", "US", "system");
      seededProfile.SetEmail("ada@example.com");
      await inMemoryProfileStore.AddAsync(seededProfile);

      Command command = ValidCommand();
      command.Email = null;
      UpdateHandler handler = CreateHandler(principalId, inMemoryProfileStore);
      (await handler.Handle(command, CancellationToken.None)).IsT0.ShouldBeTrue();

      DomainProfile? storedProfile = await inMemoryProfileStore.FindAsync(profileId);
      storedProfile.ShouldNotBeNull();
      storedProfile.Email.ShouldBeNull();
    }

    private static Command ValidCommand() => new()
    {
      DisplayName = "Ada",
      Email = "ada@example.com",
      Language = "en-US",
      Region = "US",
      Theme = "dark",
      Notifications = true
    };

    private static UpdateHandler CreateHandler(PrincipalId? principalId, IProfileStore profileStore)
    {
      return new UpdateHandler(
        new StubCurrentPrincipalAccessor(principalId),
        profileStore);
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
