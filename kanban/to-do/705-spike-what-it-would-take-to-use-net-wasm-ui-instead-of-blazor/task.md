# Spike: what would it take to use NetWasm.UI instead of Blazor

## Description

[NetWasm.UI](https://github.com/matengo/NetWasm.UI) is a C# UI framework that compiles ahead of time to WebAssembly without the Blazor runtime. The project reports much smaller downloads and faster updates than Blazor WebAssembly. We have a lot of Blazor, so this spike finds out what a move would cost and whether it is worth it.

Build one real page of ours in it, beside the Blazor app, and write down what we learned. Nothing in the running app changes.

The starting point, read on 2026-12-26:

- `source/container-apps/web/projects` has 182 `.razor` files. They use Interactive Server, WebAssembly and Auto render modes.
- **Fluent UI is probably the largest piece.** About 30 different Fluent UI Blazor components are used, `FluentButton` alone 158 times. They are Blazor components and do not run in NetWasm.UI. It has its own headless components (`NwUi.Primitives`), which come without styling.
- The app also uses TimeWarp.State and State.Plus, TimeWarp.Components, FluentValidation, QuickGrid, the Blazor AI components and WebAssembly authentication.
- NetWasm.UI components are written in `.nwui` files. The syntax is close to Razor, but it is a different component model based on signals.
- It can be hosted in ASP.NET Core (`NwUi.AspNetCore`). Server rendering with hydration is in preview.

## Depends on

- TimeWarpEngineering/timewarp-state#188

## Checklist

- [ ] List what our Blazor code depends on and give each item a verdict: works as it is, has an equivalent, needs a rewrite, or has no answer. Cover pages and the shell, Fluent UI components, forms and validation, sign-in and passkeys, routing, server rendering, CSS isolation, JavaScript interop, localization if used, and the browser and component tests.
- [ ] Rebuild one real page under `spikes/`: it loads data through one of our `web-contracts` contracts, has a form with validation, and uses TimeWarp.State as the timewarp-state card recommends.
- [ ] Serve it from ASP.NET Core and call the existing API as a signed-in user.
- [ ] Say whether `web-contracts` can be shared as it is. It targets `net11.0`, and NetWasm.UI apps target `net10.0-netwasm`.
- [ ] Say how Fluent UI's look could be kept: the Fluent web components, our own styled components, or something else. Try the most likely one on the page.
- [ ] Measure both versions of the page ourselves, on the same machine and with published builds: bytes downloaded, time until it can be used, and build time.
- [ ] Say whether both can live in one app and move page by page, or whether it is all or nothing.
- [ ] Say what our agents, analyzers and skills would lose or need, because they are written for `.razor` files.
- [ ] Write the answer in `report/`: cost by area, risks, and one recommendation (go, wait, or no). If wait, name what we are waiting for.

Done when: the page runs beside the Blazor app from a documented command, and the report has our own measurements and a recommendation.

## Constraints

- It is a spike. Keep it out of the solution build, the template output and the deployed app.
- Do not quote the project's own benchmark figures as our result.
- Pin the NetWasm.UI and NetWasm.Sdk versions used. NetWasm.UI is at 0.x and its API may still change.
- Record the license terms. NetWasm.UI is MIT. The NetWasm compiler and tools use the NetWasm Community License, which is free only below a company size and revenue limit. That matters for people who build on the template.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

- Steven, 2026-12-25: "We should also create a task in time warp architecture. To see what it would take. To implement this. Probably a spike. Because we've got a lot of blazor everywhere."
- Release that prompted it: https://github.com/matengo/NetWasm.UI/releases/tag/v0.23.0
- Useful pages in its `docs/`: `embedding.md`, `ssr.md`, `server-functions.md`, `libraries.md`, `components.md`, `benchmarks.md`.
