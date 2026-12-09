# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** branch `task/582-investigate-yarp-http-port-63620-collision-under` vs `master`, checked against the original task and `## Goal (implementer restatement)`.

## Summary

`IngressResource.Add` now treats `DcpPublisher:RandomizePorts=true` as isolated mode and skips both ingress pins, so the `http` endpoint is no longer forced proxyless on 63620. `dev run` (`RandomizePorts` unset or false) still pins https 63610 and http 63620 in-process. The new model test and the updated `dev run` fact cover both sides without calling `StartAsync`.

The restatement matches the original research questions and the clause that a trivial, self-contained fix lands here. No misread.

I checked the cited Aspire 17.0.1 assemblies (not a build or test run). `ConfigureDefaultDcpOptions` reads section `DcpPublisher` key `RandomizePorts`. `GetEffectiveIsProxied` keeps an explicit `IsProxied` value, and `TryGetEffectiveFixedPublicPort` keeps a configured port when that value is false, which is why the old proxyless 63620 survived isolated mode. `DashboardServiceHost.ResolveEndpoint` zeros the resource-service port when randomization is on, so 22124 is not a second isolated collision. The CLI binary contains `DcpPublisher__RandomizePorts` and `Aspire run isolated. Isolated UserSecretsId`. `Aspire.Hosting.Testing` defaults `DcpPublisher:RandomizePorts` to true and does not overwrite a command-line value, so `Default_Config_Should_Keep_DevRun_Pins` passing `--DcpPublisher:RandomizePorts=false` is the right `dev run` fact. The only `IsProxied = false` in the AppHost tree is the pin branch this change skips. Launch-profile ports in Results match `launchSettings.json` (dashboard 17304/15217, OTLP 21130, resource service 22124, yarp 63610/63620, web 63611/63621, api 63612/63622, grpc 63613/63623).

`## Results` records `./bin/dev build` (0 warnings), the closed-box guard file (5 passed, including the new fact), the two related ingress suites, and a live `aspire start --isolated` beside master (ingress Healthy on http 38185 / https 44957, `GET /` 200, master still on 63620). That record covers the change. `IsExplicitlyProxied.ShouldNotBe(false)` matches the bug: an explicit false is what DCP refuses to randomize; null stays proxied under `RandomizePorts`.

No issues.

## Issues
