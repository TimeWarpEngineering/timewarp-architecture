#!/usr/bin/env -S dotnet --
#:project $(SourceDirectory)container-apps/web/projects/web-application/web-application.csproj
#:package TimeWarp.Jaribu
#:package Shouldly
#:property PublishAot=false

#region Purpose
// Host-free proof that Announcement and Lifecycle refuse when either unsubscribe prerequisite is missing and no provider handles one-click.
#endregion

#region Design
// The two missing prerequisites are the durable data-protection ring and an HTTPS public origin.
// Each test leaves provider-managed unsubscribe unverified, which is the state the refusal covers.
// Transactional mail and a verified provider path stay allowed. The class is internal so the
// Jaribu underscores are not public identifiers.
#endregion

//-:cnd:noEmit
#if !JARIBU_MULTI
return await TimeWarp.Jaribu.TestRunner.RunAllTests();
#endif
//+:cnd:noEmit

namespace TimeWarp.Architecture.Mail
{

  using Shouldly;
  using static TimeWarp.Jaribu.TestRunner;

  internal class NonTransactionalSendGuard_Given_
  {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Register() => RegisterTests<NonTransactionalSendGuard_Given_>();

    public static Task MissingDurableKeyRing_Should_RefuseAnnouncementAndLifecycle()
    {
      InvalidOperationException announcementInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Announcement,
          durableKeyRing: false,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      announcementInvalidOperationException.Message.ShouldContain("unsubscribe");
      InvalidOperationException lifecycleInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Lifecycle,
          durableKeyRing: false,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      lifecycleInvalidOperationException.Message.ShouldContain("unsubscribe");
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Transactional,
          durableKeyRing: false,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      return Task.CompletedTask;
    }

    public static Task MissingHttpsPublicOrigin_Should_RefuseAnnouncementAndLifecycle()
    {
      InvalidOperationException announcementInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Announcement,
          durableKeyRing: true,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: false));
      announcementInvalidOperationException.Message.ShouldContain("unsubscribe");
      InvalidOperationException lifecycleInvalidOperationException = Should.Throw<InvalidOperationException>(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Lifecycle,
          durableKeyRing: true,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: false));
      lifecycleInvalidOperationException.Message.ShouldContain("unsubscribe");
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Transactional,
          durableKeyRing: true,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: false));
      return Task.CompletedTask;
    }

    public static Task VerifiedProviderOrWorkingEndpoint_Should_AllowAnnouncement()
    {
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Announcement,
          durableKeyRing: false,
          httpsPublicOrigin: false,
          providerManagedUnsubscribe: true));
      Should.NotThrow(() =>
        NonTransactionalSendGuard.RequireUnsubscribePath(
          MailCategory.Lifecycle,
          durableKeyRing: true,
          httpsPublicOrigin: true,
          providerManagedUnsubscribe: false));
      return Task.CompletedTask;
    }
  }
}
