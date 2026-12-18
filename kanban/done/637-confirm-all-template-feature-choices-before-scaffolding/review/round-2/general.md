# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** fix delta since round 1, commit `7ff7aeeb7` (`skills/tw-architecture-start/SKILL.md` flag table and `tests/tools/architecture-start-tests/architecture-start-documents-tests.cs`). Rubric: `tw-review-standards` Evidence policy and Review rubric. Facts read from `ingress-resource.cs` `ConfigureRoutes`, `program.cs` publish edge, `IngressPaths`, and `goldens/ingress/WebServerApiRoutePrefixes.g.cs`. Gates in `work.md` `## Results` were read and not re-run.

## Summary

Round 1 M1 is fixed. The `--yarp` Includes cell now says `web-server` owns each hosted `/api/<segment>/*` prefix in `WebServerApiRoutePrefixes` plus `/api` and `/api/health`, the remaining `/api/*` catch-all goes to `api`, `/grpc/*` goes to `grpc`, and other paths go to `web-server`. The dependency cell says the published `web-server` is the Container Apps edge when `yarp` is off and `web` is on. That matches `ConfigureRoutes` (`/api/{**catch-all}` to api at line 361, each `/{prefix}/{**catch-all}` plus `IngressPaths.TipDiscoveryAliasPath` `/api` and `WebServerHealthPath` `/api/health` to web-server at lines 369–375, `/grpc/{**catch-all}` at line 382, pathless route at line 386) and `program.cs` lines 92–97. The examples `/api/identity` and `/api/settings` are in the golden prefix list. The documents test locks those sentences and rejects `routes `/api/*` to`. The implementer restatement matches the task. No new issues.

## Issues

<!-- No new issues. Prior M1 is fixed; see merged.md. -->
