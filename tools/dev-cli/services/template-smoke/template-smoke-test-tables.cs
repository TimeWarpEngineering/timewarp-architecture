#region Purpose
// Co-located Jaribu runfile and family-aggregator tables the generated-app test tiers iterate.
#endregion
#region Design
// Task 135: co-located runfiles compile into no layer project (registered-unrouted "tests" suffix,
// feature-filename-grammar.json), so the ordinary solution build is blind to them; these tables name
// the files tiers 1-2 check. Task 136: aggregators are not in .slnx, so tier 3 runs them by directory.
// RequiredFamilies lets a flag-off entry assert the artifacts are ABSENT. A new family aggregator needs
// a JaribuFamilyAggregators entry.
// Task 528: FamilyTestArtifacts names the flag-owned test projects and files outside those two tables
// (the api and yarp integration projects, the grpc superhero tests), so an excluded grpc or yarp family
// has something to assert absent. Tier 1 also checks that each path is present: a renamed path would
// make the flag-off absence check pass vacuously. Each entry lists every flag whose exclude removes it (template.json
// excludes tests/container-apps/yarp/** under !web as well as !yarp), so the presence half holds in
// every variant.
// CoLocatedTestFiles includes hello because that runfile is web-only, so a
// no-api variant still runs it. JaribuMultiGuardLines are the preamble lines whose
// presence after generation shows the cnd:noEmit escape kept the directives.
#endregion

namespace DevCli.Services;

internal static class TemplateSmokeTestTables
{
  public static readonly (string Family, string RelativePath)[] CoLocatedTestFiles =
  [
    ("web", "source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs"),
    ("api", "source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs"),
    ("web", "source/container-apps/web/features/hello/hello/hello-tests.cs"),
  ];

  public static readonly (string[] RequiredFamilies, string RelativeProjectDir)[] JaribuFamilyAggregators =
  [
    (["web"], "tests/container-apps/web/web-jaribu-tests"),
    (["api"], "tests/container-apps/api/api-jaribu-tests"),
    (["web", "api"], "tests/common/timewarp-testing-tests"),
  ];

  public static readonly (string[] RequiredFamilies, string RelativePath)[] FamilyTestArtifacts =
  [
    (["api"], "tests/container-apps/api/api-server-integration-tests"),
    (["api"], "tests/common/timewarp-testing/applications/api-test-server-application.cs"),
    (["web", "grpc"], "tests/container-apps/web/web-spa-integration-tests/features/superhero"),
    (["web", "yarp"], "tests/container-apps/yarp/yarp-integration-tests"),
    (["web", "yarp", "grpc"], "tests/container-apps/yarp/yarp-integration-tests/grpc-route-ingress-path-tests.cs"),
    (["yarp"], "tests/common/timewarp-testing/applications/yarp-test-server-application.cs"),
  ];

  public static readonly string[] JaribuMultiGuardLines =
  [
    "#if !JARIBU_MULTI",
    "return await TimeWarp.Jaribu.TestRunner.RunAllTests();",
    "#endif",
  ];
}
