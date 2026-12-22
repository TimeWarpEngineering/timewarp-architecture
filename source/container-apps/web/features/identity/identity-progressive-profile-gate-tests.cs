#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007;IDE0008

#region Purpose
// Jaribu runfile: progressive profile and agent-human link are never register/session/payment gates.
#endregion

#region Design
// Passkey register, agent-key register, token issuance, and metered (paid) capability do not
// take IProfileStore or IAgentHumanLinkStore.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.Identity.ProgressiveProfileGate
{

  using System;
  using System.Linq;
  using System.Reflection;
  using System.Threading.Tasks;
  using Shouldly;
  using TimeWarp.Architecture.Features.AgentLinks.Application;
  using TimeWarp.Architecture.Features.Identity.Application;
  using TimeWarp.Architecture.Features.MeteredCapability.Application;
  using TimeWarp.Architecture.Features.Profiles.Application;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Application")]
  internal class ProgressiveProfile_Is_Not_A_Gate_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ProgressiveProfile_Is_Not_A_Gate_Given_>();

    public static Task PasskeyRegistration_Should_Not_Depend_On_ProfileStore()
    {
      Type handlerType = typeof(CompletePasskeyRegistration.Handler);
      AssertHandlerDoesNotTake(handlerType, typeof(IProfileStore));
      AssertHandlerDoesNotTake(handlerType, typeof(IAgentHumanLinkStore));
      return Task.CompletedTask;
    }

    public static Task AgentKeyRegistration_Should_Not_Depend_On_ProfileStore()
    {
      Type handlerType = typeof(CompleteAgentKeyRegistration.Handler);
      AssertHandlerDoesNotTake(handlerType, typeof(IProfileStore));
      AssertHandlerDoesNotTake(handlerType, typeof(IAgentHumanLinkStore));
      return Task.CompletedTask;
    }

    public static Task TokenIssuance_Should_Not_Depend_On_ProfileStore()
    {
      Type handlerType = typeof(CompleteAgentTokenIssuance.Handler);
      AssertHandlerDoesNotTake(handlerType, typeof(IProfileStore));
      AssertHandlerDoesNotTake(handlerType, typeof(IAgentHumanLinkStore));
      return Task.CompletedTask;
    }

    public static Task MeteredCapability_Should_Not_Depend_On_ProfileOrLinkStore()
    {
      Type handlerType = typeof(InvokeMeteredCapability.Handler);
      AssertHandlerDoesNotTake(handlerType, typeof(IProfileStore));
      AssertHandlerDoesNotTake(handlerType, typeof(IAgentHumanLinkStore));
      return Task.CompletedTask;
    }

    private static void AssertHandlerDoesNotTake(Type handlerType, Type forbiddenType)
    {
      ConstructorInfo constructorInfo = handlerType.GetConstructors().ShouldHaveSingleItem();
      constructorInfo.GetParameters()
        .Select(parameterInfo => parameterInfo.ParameterType)
        .ShouldNotContain(forbiddenType);
    }
  }

}
