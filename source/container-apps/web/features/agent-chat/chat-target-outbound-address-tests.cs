#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-contracts/web-contracts.csproj
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1707;CA1849;IDE0161;IDE0021;IDE0058;IDE0211;IDE0007

#region Purpose
// The outbound IP classifier blocks loopback, private, metadata, CGNAT, ULA, reserved, IPv4-mapped, and IPv4-embedding IPv6 forms, and allows public addresses.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Features.AgentChats
{

  using System.Net;
  using Shouldly;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Jaribu;
  using static TimeWarp.Jaribu.TestRunner;

  [TestTag("Unit")]
  internal class ChatTargetOutboundAddress_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<ChatTargetOutboundAddress_Given_>();

    [Input("127.0.0.1")]
    [Input("127.0.0.2")]
    [Input("::1")]
    [Input("10.0.0.1")]
    [Input("172.16.0.1")]
    [Input("192.168.1.1")]
    [Input("169.254.169.254")]
    [Input("100.64.0.1")]
    [Input("0.0.0.0")]
    [Input("0.1.2.3")]
    [Input("::")]
    [Input("224.0.0.1")]
    [Input("255.255.255.255")]
    [Input("fc00::1")]
    [Input("fd12:3456:789a::1")]
    [Input("fe80::1")]
    [Input("ff02::1")]
    [Input("::ffff:127.0.0.1")]
    [Input("::ffff:10.0.0.1")]
    [Input("::ffff:169.254.169.254")]
    [Input("::ffff:192.168.0.1")]
    [Input("::ffff:100.64.0.1")]
    [Input("240.0.0.1")]
    [Input("254.1.2.3")]
    [Input("64:ff9b::a9fe:a9fe")]
    [Input("64:ff9b::808:808")]
    [Input("64:ff9b:1::a9fe:a9fe")]
    [Input("2002:a9fe:a9fe::1")]
    [Input("2001:0:4136:e378:8000:63bf:3fff:fdd2")]
    [Input("::a9fe:a9fe")]
    [Input("::7f00:1")]
    public static Task Blocked_Addresses_Should_Be_Refused(string address)
    {
      ChatTargetOutboundAddress.IsBlocked(IPAddress.Parse(address)).ShouldBeTrue();
      return Task.CompletedTask;
    }

    [Input("8.8.8.8")]
    [Input("1.1.1.1")]
    [Input("203.0.113.10")]
    [Input("2001:4860:4860::8888")]
    [Input("::ffff:8.8.8.8")]
    [Input("2606:4700:4700::1111")]
    [Input("223.255.255.255")]
    public static Task Public_Addresses_Should_Be_Allowed(string address)
    {
      ChatTargetOutboundAddress.IsBlocked(IPAddress.Parse(address)).ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Blocked_Exception_Uses_The_Fixed_Message_And_Unwraps()
    {
      ChatTargetOutboundBlockedException chatTargetOutboundBlockedException = new();
      HttpRequestException wrappedHttpRequestException = new("connect", chatTargetOutboundBlockedException);

      chatTargetOutboundBlockedException.Message.ShouldBe(ChatTargetOutboundAddress.BlockedMessage);
      chatTargetOutboundBlockedException.Message.ShouldNotContain("127");
      ChatTargetOutboundAddress.IsBlockedException(chatTargetOutboundBlockedException).ShouldBeTrue();
      ChatTargetOutboundAddress.IsBlockedException(wrappedHttpRequestException).ShouldBeTrue();
      ChatTargetOutboundAddress.IsBlockedException(new HttpRequestException("connection refused")).ShouldBeFalse();
      return Task.CompletedTask;
    }

    public static Task Http_Payload_Is_Not_An_Acceptable_Chat_Target()
    {
      ChatTarget.FromPayload(
        """{"endpoint":"http://llm.example.test/v1","model":"example-model","apiKey":"xai-test-key-398-aaaa"}""")
        .ShouldBeNull();
      ChatTarget.FromPayload(
        """{"endpoint":"https://llm.example.test/v1","model":"example-model","apiKey":"xai-test-key-398-aaaa"}""")
        .ShouldNotBeNull();
      return Task.CompletedTask;
    }
  }
}
