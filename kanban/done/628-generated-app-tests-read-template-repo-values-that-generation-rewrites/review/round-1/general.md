# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/628-generated-app-tests-read-template-repo-values-that` vs `master`, the code those routes reach, and the `## Results` / `### How to validate` record in `work.md`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The web server renders `timewarp-identity` and `host-discovery` on each request and sets each index digest to the SHA-256 of the UTF-8 bytes that skill route writes. Protocol wording lives in `AgentKeySkillProtocol` in TimeWarp.Identity, which `template.json` excludes from generated apps, so generation does not rewrite it. Host facts come from `[ApiRoute]` (`ContractRoute`), `AgentScopes.All`, brand configuration, and the discovery constants. The digest test collects every mismatched URL. The OpenAPI typed-id test builds schema keys from `Type.FullName`. The recorded build, the edited tests, and the SmokeDefault generated-app run of those two classes cover the change. No violation.

## Issues

<!-- none -->
