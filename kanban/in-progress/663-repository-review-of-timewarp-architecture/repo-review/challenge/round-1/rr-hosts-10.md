# RR-hosts-10 by grok-4.7 (reviewer-grok)

I'll judge only RR-hosts-10 against the review standard, the finding, and the cited code. Reading those sources first.

The finding claims two CORS policies share id 0 and the type family is more than current callers need. I'll check the enumeration lookup, callers, and the cited suppressions.

RR-hosts-10 Revise

The shared value and the unused example member are real. The lookup throw, the "one method that throws" line, the impact, and the remedy do not hold as written.

`AnyPolicy` and `ExamplePolicy` both pass value `0` (`any-policy.cs:19`, `example-policy.cs:23`). `CorsPolicy` publishes both as public static fields (`cors-policy.cs:20-22`). `Enumeration.Members` throws `InvalidOperationException` with the text `is ambiguous` when two members share a value (`enumeration.cs:130-135`, `:176-177`). `GetAll`, `From*`, and `TryFrom*` all build that index (`enumeration.cs:53-74`). Nothing in `source/` or `tests/` calls those on `CorsPolicy`. `.Apply` and `.Name` do not. Api, web, and grpc call only `AnyCorsPolicy` (`api-server/program.cs:81`, `:149`; `web-server/program.cs:221`, `:306`; `grpc-server/program.cs:42-49`, `:57`, `:59`).

`ExamplePolicy` is a private nested class (`example-policy.cs:21`). Its own `Apply(IServiceCollection)` registers placeholder origins and `AllowCredentials` (`:35-49`) and does not throw. The throwing method is the base two-argument `Apply` (`cors-policy.cs:32-35`), which `ExamplePolicy` does not override. That base throw is the fail-loud path the Design at `cors-policy.cs:8-9` describes. `CorsPolicy` is the only production `Enumeration` subclass (`enumeration.cs:6-7` cites it). Those three hosts use `.Apply` and `.Name` together, which is the invariant in `cors-policy.cs:6-7`.

`TimeWarp.Foundation.Server` is packable (`foundation-server.csproj:3`). `.template.config/template.json:67` excludes `source/foundation/**`. `Directory.Build.props:17` suppresses CA1861 for the example origin array, the only `new[]` under `source/foundation/`. `:9` suppresses CA1034 for nested `AnyPolicy`, the only nested public type there.

Corrected claim: Opportunity. `ExampleCorsPolicy` is an unused public field on `TimeWarp.Foundation.Server`, and it shares value `0` with `AnyCorsPolicy`.

Trigger. The unused field ships in the package today. The ambiguous-index throw is constructed: no caller builds the `CorsPolicy` member index.

Impact. `ExampleCorsPolicy.Apply` would register credentialed CORS for placeholder origins, and the first `GetAll`/`From*`/`TryFrom*` on `CorsPolicy` throws. A generated app cannot edit that list.

Fix. Delete `ExamplePolicy` and `ExampleCorsPolicy`. Keep `AnyPolicy`. Remove the CA1861 suppression. Leave CA1034 while `AnyPolicy` stays a nested public type.

Recurrence. None after that deletion. A later second member needs its own value; the runtime index already rejects a repeat, and no analyzer does.

Status: complete
