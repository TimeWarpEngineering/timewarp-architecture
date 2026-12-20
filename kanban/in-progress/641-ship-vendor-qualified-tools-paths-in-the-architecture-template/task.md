# Ship vendor-qualified .tools paths in the Architecture template

## Description

Ship the Stage 1 template defaults from the [Flow 266 rollout](https://github.com/TimeWarpEngineering/timewarp-flow/blob/master/kanban/done/266-roll-out-tools-conventions-after-the-nuru-pilot/report/rollout.md). Generated apps should get DevCli configuration in `.tools/timewarp/dev-cli/dev.jsonc` while existing repositories continue to read legacy `.timewarp/dev.jsonc`.

## Checklist

- [ ] Raise the `TimeWarp.Nuru.DevCli` pin in `Directory.Packages.props` to 4.0.0-beta.26 or later. Reuse the wave upgrade if it has already landed. Verify the resolved package in the template repository and generated app.
- [ ] Update the Architecture template project to pack the DevCli config into `.tools/timewarp/dev-cli/dev.jsonc`. Keep Architecture's own config available at its current path for this stage. Verify generation emits the canonical config without a duplicate legacy copy.
- [ ] Update the template-repository workflow's config discovery and path classification, including `BuildConfigFile`, `workflow-path-classes`, the corresponding tests, and the template smoke manifest. Prefer the canonical path and preserve legacy discovery and existing failure behavior. Classify both paths while the legacy checkout and existing generated apps are supported.
- [ ] Add `.tools/**` to the generated app workflow push filter and retain `.timewarp/**` for existing workflows. Test that a canonical config edit triggers the intended build and that a generated app can run DevCli using only the canonical file.
- [ ] Verify template package contents, generation, DevCli smoke and classifier tests. Record the package or commit downstream users should use and any template propagation instructions.

## Notes

This task covers TimeWarp-owned template and DevCli inputs. Keep Git hooks, platform discovery paths, and Architecture's own audit baselines in place. Architecture's source-tree relocation follows in Stage 3. Crunchit follows the template workflow change and also needs its own compatible DevCli pin and push filter. Flow's Stage 2 Ganda-only migrations do not require this template task.

## Session

- Created: 01a28665-e79a-7312-8099-77b8900cd94d (2026-12-20)
