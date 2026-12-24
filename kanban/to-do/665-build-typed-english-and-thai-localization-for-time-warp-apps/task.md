# Build typed English and Thai localization for TimeWarp apps

## Description

Develop shared multilingual support in TimeWarp Architecture, with TimeWarp Financial as the first consumer and English (`en`) and Thai (`th`) as the initial supported languages. A Razor component should consume ordinary C# members, for example `@Text.AccountBalance`, `@Text.Welcome(User.Name)`, and `@Text.TransferFunds`. Missing members, invalid argument types, and missing required translations should fail at build time. Keep text close to the feature that owns it and make the same messages available to renderers outside Blazor.

## Checklist

### Phase 1 — Prove the typed API and language switching

- [ ] Prototype `IAccountText` with handwritten `EnglishAccountText` and `ThaiAccountText` on a generic Architecture example or test fixture that exercises the same UI needs. Cover labels, greeting, transfer action, and pending transactions. Use typed arguments and complete translatable messages so languages can reorder them freely. Apply CLDR plural rules: English uses `one` and `other`, and Thai uses `other`.
- [ ] Add a per-user provider backed by TimeWarp.State `LocalizationState` and `ChangeLanguageAction`. Switch language without a page reload or losing in-progress form state. Resolve and persist preferences for anonymous and authenticated users, define their precedence and deterministic fallback, keep SSR and hydration aligned, and update the document language for assistive technology.
- [ ] Model language, formatting culture, time zone ID, and calendar independently. Format explicitly in .NET. Demonstrate the same date as 23 Dec 2026 in Gregorian and the equivalent in Buddhist year 2569. Keep account and report currency in domain `Money` values independent of language and locale.
- [ ] Carry structured failures through the boundary. Render an `InsufficientFunds` code plus available and requested amounts and currency, and verify that an already-displayed failure updates when language changes. Demonstrate rendering with explicit recipient preferences for email, PDF, reports, and notifications independently of Blazor.

### Phase 2 — Generate the typed API

- [ ] Implement an incremental Roslyn generator that reads feature-local `account.messages.yaml` and optional component-local `Foo.razor.messages.yaml`. Store English and Thai together per message, with explicit named parameter types and plural selectors. Emit the same typed API as the prototype with AOT-compatible output and no runtime YAML parsing or string-key lookups.
- [ ] Share common UI vocabulary where meaning matches and allow feature overrides where context changes translation. Keep feature-specific financial terms in their owning slice.
- [ ] Provide precise build diagnostics with fixture coverage. Use TWL001 missing translation, TWL002 unknown parameter, TWL003 missing parameter, TWL004 duplicate entry, TWL005 invalid plural, TWL006 unsupported language, and TWL007 empty translation. Verify stale and invalid catalogs and wrong C# call sites fail at the appropriate point.

### Phase 3 — Establish the authoring and review workflow

- [ ] Add dev commands or equivalents for validation, coverage reporting, translation and review, import/export, and proposals for unused messages that a reviewer can confirm. Track versioned source fingerprints and flag translations whose source meaning or signature has changed.
- [ ] Support AI-assisted draft translation at development time using surrounding Razor context, typed message parameters, and a shared glossary. Require approved native-language review for shipped translations.
- [ ] Add a pseudo-locale and a hardcoded Razor copy analyzer with explicit, reviewable exemptions. Verify accessibility text, overflow and reflow, Thai combining marks and line breaking, font coverage and mixed scripts, locale and calendar formatting, and PDFs in both languages.

### Phase 4 — Evaluate extraction

- [ ] After Architecture and Financial exercise the approach, evaluate extraction of reusable core abstractions for preference resolution, formatting, and message rendering, plus separate generator and Blazor integration components. Record the evidence and extraction decision. Keep Financial vocabulary with Financial.

## Notes

Use a handwritten implementation to test the product and API design before committing to a catalog schema. Consider .resx with IStringLocalizer, which provides established .NET integration with XML resources and typically exposes runtime string keys. JSON dictionaries are familiar but still require validation and a typed API. Database catalogs suit runtime editing but add deployment and validation concerns and are unnecessary for the initial build-owned UI catalog. Handwritten interfaces and language classes make the prototype easy to iterate, while generated YAML scales maintenance and gives translators feature-level context. For complex localized legal, onboarding, or documentation experiences, optional language-specific Razor presentations may share application state and behavior.

Illustrative catalog shape:

```yaml
AccountBalance:
  en: Account balance
  th: ยอดเงินในบัญชี
Welcome:
  parameters:
    name: string
  en: "Welcome, {name}"
  th: "ยินดีต้อนรับ {name}"
TransferFunds:
  en: Transfer funds
  th: โอนเงิน
PendingTransactions:
  parameters:
    count: int
  pluralBy: count
  en:
    one: "{count} pending transaction"
    other: "{count} pending transactions"
  th:
    other: "รายการที่รอดำเนินการ {count} รายการ"
```

Keep consumer-specific names and copy out of shipped Architecture template sources. The Architecture task owns the typed English/Thai prototype and reusable design. TimeWarp Financial owns the real screen pilot. Its backlog task 005 already covers English/Thai localization with a .resx proposal. Coordinate the typed API and approach with that existing work in the Financial repo before implementing its pilot.

## Session

- Created: 01a2a34b-6bf9-7063-bd8c-b1b6ab6d29c6 (2026-12-23)
