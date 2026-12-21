# Serve Release-published web assets in Aspire demo mode

## Description

Add `dev run --demo` for public demonstrations of the template app. The demo at `https://arch.timewarp.work` runs behind Caddy against local Aspire. Visitors should download the optimized, published browser payload when they activate WebAssembly.

## Requirements

- Run the Release-published web app and its published WebAssembly client under the local Aspire AppHost. Confirm that requests serve files from the publish output, including after an ordinary Debug run.
- Retain the Aspire dashboard, local service discovery, and compatibility with the existing Caddy route at `arch.timewarp.work`.
- Preserve the existing behavior of ordinary `dev run`.
- Verify the browser uses the trimmed publish output and receives compressed assets where supported. The demo must neither download debug-only NuGet assets such as `TimeWarp.State.DevTools.Wasm` or debug symbols nor perform State DevTools endpoint discovery or export spans.
- Compare the normal Debug run and demo mode with fresh browser sessions. Exercise the same flow through WebAssembly activation, record transferred bytes for each run, and verify the demo reduces visitor download size.

## Checklist

- [ ] Implement and document `dev run --demo`, including how the published app is started within Aspire.
- [ ] Smoke-test the dashboard, service discovery, Caddy route, and ordinary `dev run`.
- [ ] Record the browser network comparison and verify published asset delivery, trimming, compression, and the absence of debug-only downloads and State DevTools network activity.

## Session

- Created: 01a2985b-3f35-7673-af8f-42eb726eba7f (2026-12-21)
