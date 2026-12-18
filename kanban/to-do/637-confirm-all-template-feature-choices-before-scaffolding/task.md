# Confirm all template feature choices before scaffolding

## Description

Update `skills/tw-architecture-start/SKILL.md` so the person creating an app can choose a template configuration that fits both the first version and the features they expect to add. A request for a Hello World app or prototype describes the app's immediate scope and does not authorize disabling any template features.

## Requirements

- Present all five flags (`web`, `api`, `grpc`, `yarp`, and `postgres`) before scaffolding. Explain what each includes, its default, and the relevant prerequisites or dependencies. Verify defaults and behavior against the template sources. All five currently default to enabled.
- Ask about the immediate app and the person's roadmap, including capabilities they may want later. If they are unsure, recommend keeping the template defaults.
- Summarize the proposed values for all five flags and wait for explicit confirmation before invoking `dotnet new timewarp-architecture` or otherwise generating the app. A minimal feature request alone cannot confirm a configuration or justify turning flags off.
- Add a skill regression eval for the prompt “Create a Hello World app”. The eval must require all five options to be presented and require confirmation before any generation.

## Checklist

- [ ] Verify the flags, defaults, prerequisites, and dependencies against the template.
- [ ] Update the skill's option discussion and pre-generation confirmation.
- [ ] Add the Hello World regression eval.
- [ ] Run `./bin/dev lint-skills`.

## Session

- Created: 01a28708-4289-7b53-8ad2-381f92f41040 (2026-12-18)
