# Brand has a logo for dark theme

## Description

`BrandOptions` carries one logo (`LogoSrc`, `LogoWidth`, `LogoHeight`, `LogoAlt`). The shell
header, the focused pages (login, logout), and the design-system brand sample all draw that one
image on both themes. An instance whose wordmark is dark ink cannot be read on the dark theme.
Crunchit hit this on 2026-12-17 at `crunchit.timewarp.work`: its navy "Crunchit Financial
Services" wordmark nearly disappears on the dark header.

Propagation: required

## Requirements

1. `BrandOptions` gains an optional dark-theme logo (for example `LogoSrcDark`). When it is
   unset, `LogoSrc` is used on both themes, so an existing instance does not change.
2. Every place that draws the brand logo picks by the active theme, including the system
   preference and the theme toggle, with no flash of the wrong logo on first paint. Prefer a
   CSS or `<picture>` answer that works before WebAssembly starts.
3. `GET /brand.json` carries the new value, and the `tw-brand` skill and the brand sample
   page document it.
4. The options validator refuses a dark logo path that does not resolve to a file, the same
   way it treats `LogoSrc`.
5. Tests: binding, the brand.json contract, and a rendered check that the dark theme uses the
   dark logo when one is set and `LogoSrc` when it is not.

## Checklist

- [ ] Optional dark-theme logo on `BrandOptions` and in `/brand.json`
- [ ] Header, focused pages, and brand sample pick by theme with no flash
- [ ] Validator, skill, and sample page updated
- [ ] Tests
- [ ] Version bump

## Session

- Created: 10f52d17-9de4-4734-8cdd-39d4e45081e1 (2026-12-17)

## Notes

- Seen by Steven on crunchit's first run behind Caddy (crunchit task 060).
- Crunchit task 068 supplies its dark wordmark once this ships.
