#region Purpose
// Gates the compose per-target command construction for `dev open` / `dev deploy migrate`.
#endregion

namespace DeployOperate_;

internal class Compose_Given_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Compose_Given_>();

  private const string Env = "# Parameter ingress-port\nINGRESS_PORT=\n\n# Parameter postgres-password\nPOSTGRES_PASSWORD=secret\n";

  public static Task Port_Should_PreferOptionThenEnvThenParameter()
  {
    ResolvedDeployParameter resolvedDeployParameter = new("ingress-port", "9200", "AppHost user secret");
    DeployCompose.ChooseComposePort("7000", "9100", resolvedDeployParameter).ShouldBe(("7000", "--port"));
    DeployCompose.ChooseComposePort(null, "9100", resolvedDeployParameter).Port.ShouldBe("9100");
    DeployCompose.ChooseComposePort(null, null, resolvedDeployParameter).ShouldBe(("9200", "ingress-port from the AppHost user secret"));
    DeployCompose.ChooseComposePort(null, null, null).ShouldBe((null, null));
    return Task.CompletedTask;
  }

  public static Task PublishedEnv_Should_TreatTheBlankIngressPortAsUnset()
  {
    DeployCompose.ParseEnvValue(Env, "INGRESS_PORT").ShouldBeNull();
    DeployCompose.ParseEnvValue("INGRESS_PORT=\"9300\"\n", "INGRESS_PORT").ShouldBe("9300");
    DeployCompose.ParseEnvValue("# INGRESS_PORT=1\n", "INGRESS_PORT").ShouldBeNull();
    return Task.CompletedTask;
  }

  public static Task ComposeLs_Should_Parse()
  {
    ComposeProject[] projects = DeployCompose.ParseComposeProjects(
      """[{"Name":"aspire-abc","Status":"running(5)","ConfigFiles":"/repo/aspire-output/docker-compose.yaml"},{"Name":"other","Status":"running(1)","ConfigFiles":"/x/a.yaml,/x/b.yaml"}]""");
    projects.Length.ShouldBe(2);
    projects[0].Name.ShouldBe("aspire-abc");
    projects[1].ConfigFiles.ShouldBe(["/x/a.yaml", "/x/b.yaml"]);
    DeployCompose.ParseComposeProjects("garbage").ShouldBeEmpty();
    DeployCompose.BuildComposeListArguments().ShouldBe(["compose", "ls", "--format", "json"]);
    return Task.CompletedTask;
  }

  public static Task ProjectChoice_Should_PreferTheNamedThenTheCheckoutsThenTheOnlyOne()
  {
    ComposeProject mineComposeProject = new("aspire-abc", "running(5)", ["/repo/aspire-output/docker-compose.yaml"]);
    ComposeProject otherComposeProject = new("other", "running(1)", ["/elsewhere/compose.yaml"]);

    DeployCompose.ChooseComposeProject([mineComposeProject, otherComposeProject], "other", "/repo", "podman").ComposeProject.ShouldBe(otherComposeProject);
    DeployCompose.ChooseComposeProject([mineComposeProject, otherComposeProject], null, "/repo", "podman").ComposeProject.ShouldBe(mineComposeProject);
    DeployCompose.ChooseComposeProject([otherComposeProject], null, "/repo", "podman").ComposeProject.ShouldBe(otherComposeProject);
    DeployCompose.ChooseComposeProject([mineComposeProject], null, "/repo-two", "podman").ComposeProject.ShouldBe(mineComposeProject);
    return Task.CompletedTask;
  }

  public static Task ProjectChoice_Should_RefuseWithTheCandidates()
  {
    ComposeProject firstComposeProject = new("one", "running(1)", ["/a/compose.yaml"]);
    ComposeProject secondComposeProject = new("two", "running(1)", ["/b/compose.yaml"]);

    ComposeProjectChoice noneComposeProjectChoice = DeployCompose.ChooseComposeProject([], null, "/repo", "podman");
    noneComposeProjectChoice.ComposeProject.ShouldBeNull();
    noneComposeProjectChoice.Refusal.ShouldNotBeNull().ShouldContain("dev deploy --target compose");
    noneComposeProjectChoice.Refusal.ShouldContain("podman compose ls");

    ComposeProjectChoice severalComposeProjectChoice = DeployCompose.ChooseComposeProject([firstComposeProject, secondComposeProject], null, "/repo", "docker");
    severalComposeProjectChoice.Refusal.ShouldNotBeNull().ShouldContain("--project-name <name>");
    severalComposeProjectChoice.Refusal.ShouldContain("one, two");

    DeployCompose.ChooseComposeProject([firstComposeProject], "missing", "/repo", "docker").Refusal.ShouldNotBeNull().ShouldContain("No running Compose project named 'missing'");
    return Task.CompletedTask;
  }

  public static Task Migrate_Should_ExecPsqlInThePostgresServiceThroughTheRuntime()
  {
    ComposeProject composeProject = new("aspire-abc", "running(5)", ["/repo/aspire-output/docker-compose.yaml"]);
    DeployCompose.BuildComposeMigrateArguments(composeProject, DeployMigrationHistory.PsqlQuietCommand).ShouldBe(
    [
      "compose", "--project-name", "aspire-abc", "--file", "/repo/aspire-output/docker-compose.yaml",
      "exec", "-T", "postgres", "sh", "-c",
      "PGPASSWORD=\"$POSTGRES_PASSWORD\" PGOPTIONS='-c client_min_messages=warning' psql -U postgres -d postgres-db -q -v ON_ERROR_STOP=1",
    ]);
    DeployCompose.BuildComposeMigrateArguments(composeProject, DeployMigrationHistory.PsqlHistoryCommand)[^1].ShouldContain("-At ");
    DeployCompose.BuildComposeMigrateArguments(composeProject, DeployMigrationHistory.PsqlHistoryCommand)[^1].ShouldContain("FROM \"__EFMigrationsHistory\"");

    DeployCompose.BuildComposeMigrateArguments(composeProject, DeployMigrationHistory.PsqlQuietCommand).ShouldNotContain("docker");
    DeployOperate.MigrationArtifact(AspireDeploy.ComposeDeployTarget).ShouldBe("efmigrations/web-migrations.sql");
    return Task.CompletedTask;
  }
}
