# Round 2 — general
**Date:** 2026-12-17
**Scope reviewed:** fix delta since round 1, commit 2ec08424b (drawer heading, rebranded drawer method,
`tw-brand` Verify bullet) plus the kitchen record in 771ce1785.

## Summary

The fix pass resolves M1. `AssertLeavingThePageRemovesTheOpenDrawerAsync` now takes the heading,
and the drawer test passes `"Welcome to " + BoundBrand.Read(hostGraph).ProductName`. That matches
how `HomePage.razor:11` builds `WelcomeTitle`. The drawer method gained the same
`configure` overload the other three suites use, and `Suites_Given_A_Rebranded_Host_` calls it
under Northwind Traders. `tw-brand` Verify names the drawer suite and product name. The recorded
`## Results` cover the fix tree: build 0/0 and the two-file run of `bound-brand-playwright-tests.cs` and
`drawer-playwright-tests.cs` both pass. No new defects in the delta.

## Re-verified

- M1 (bug) — fixed. `drawer-page-asserts.cs:124` waits on the passed heading;
  `drawer-playwright-tests.cs:142` builds it from the bound `ProductName`;
  `bound-brand-playwright-tests.cs:38-39` runs the method with `Rebrand`, which sets
  `ProductName = "Northwind Traders"`. The Design regions of both test files say so.

## Checked and not raised

- No other `Welcome to` or template product-name literal remains under
  `tests/container-apps/web/web-spa-playwright-tests/` (`rg -n "TimeWarp\.Architecture|Welcome to|55409c|timewarp-horizontal"`).
  The hits left are namespaces and Design-region prose.
- The first-paint test still matches the GitHub nav link URL. `NavMenu.razor:208` hard-codes that
  href in the shell; it is not a `BrandOptions` field, so a configuration-only rebrand does not change it.
- `CreateWebAsync(configure)` with `configure: null` keeps the plain run identical to before.

## Issues

None.
