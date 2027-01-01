# Compose per-tenant brand overrides on first paint

Lands-with: 729

## Description

Compose an allow-listed tenant mark over the deployment `BrandOptions` section and serve it on the document tenant's first paint. The contrast pairs, the allow-list, and the document URL rules are `skills/tw-tenancy/SKILL.md`. `BrandOptions` stays the deployment section and does not read a tenant (`tw-brand`).

## Checklist

- [ ] Empty override fields inherit from the deployment section before validation. An empty role color that fails its pair is replaced by the tenancy default in `tw-tenancy` before the tenant override applies. Save uses `IsProductName`, `IsAssetReference`, and `IsHexColor` on the composed value, then the contrast pairs in `tw-tenancy`, expanding `#RGB` first. Those ratios stay as written
- [ ] A name-only override saved against the shipped `BrandOptions` (`Tokens.Secondary` `#0085b2` in `web-server/appsettings.json`) succeeds. The composed `Secondary` is `#006f96` and its contrast on `#ffffff` is at least 4.5:1. A generation without `tenancy` still serves `#0085b2`
- [ ] `/brand.css`, `/brand.json`, and `/manifest.json` render that composition for the document tenant from task 729-001. Their URLs and the document base href include that tenant. The ETag is the composed bytes
- [ ] Assets stay `IsAssetReference` URLs. Bytes wait for task 731. Do not call `IFeedbackAttachmentBlobStore`
- [ ] There is no tenant stylesheet and no tenant `<style>`. Component CSS still reads `--twe-*` role tokens only
- [ ] `BrandThemeScript` does not persist the tenant seed into origin-wide `fluentui-blazor:theme-settings`. Light and dark mode may stay shared
- [ ] A generation without `tenancy` still serves the deployment section from the current brand endpoints

## Depends on

- 729-001
- 729-002

## Notes

Two tenants that share one `/brand.css` URL are not partitioned by `Cache-Control: no-cache`. The document URL has to differ.
