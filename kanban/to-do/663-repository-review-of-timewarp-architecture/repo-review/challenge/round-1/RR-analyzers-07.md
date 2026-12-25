# RR-analyzers-07 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-07 against the review standard, the finding's evidence, and the cited code.

RR-analyzers-07 Uphold

`ChainHasPresenceRule` (`contract-nullability-validator-analyzer.cs:126-140`) walks outward from `RuleFor` and returns true at the first `NotEmpty` or `NotNull`. A later `When` or `Unless` is never read. The descriptor at line 39 limits TWA0002 to an unconditional presence rule. FluentValidation 12.2.0 `DefaultValidatorOptions.When` / `Unless` default `applyConditionTo` to `AllValidators`, which conditions every validator already in the chain. `RuleFor(x => x.Email).NotEmpty().When(x => x.Wants)` on `string? Email` therefore allows null when `Wants` is false, and the analyzer still reports TWA0002. The same return happens with `WithMessage` between the two calls. The eight tests in `contract-nullability-validator-analyzer-tests.cs` cover only bare `NotEmpty` / `NotNull`.

No validator in this tree puts `NotEmpty` or `NotNull` on a nullable property under `When` or `Unless`. Chained `When` calls (`profile-details-contracts.cs:165-168`, `submit-feedback-contracts.cs:93-95`, the chat-target model lists, `assistant-name-details-contracts.cs:29-31`) sit on `Must`, `MaximumLength`, or `EmailAddress`. `string? Email` stays clean because that chain has no presence rule. Block-form `When(() => RuleFor(...).NotEmpty())` in the options validators uses non-nullable strings, so TWA0002 does not fire. The trigger stays constructed.

`Directory.Build.props:66` and `:75` set `TreatWarningsAsErrors` and `CodeAnalysisTreatWarningsAsErrors`. That file is packed. A hit fails the build. The diagnostic then tells the author to make the property non-nullable or drop the rule. Both are wrong for a presence rule that runs only in one case. The Design region’s “contradiction” sentence (`contract-nullability-validator-analyzer.cs:7-9`) is the same defect. Its detection sketch at lines 12-14 omits conditions; that sketch is what the walker implements.

Skipping a chain that contains `When` or `Unless` matches the default `AllValidators` case the finding measured, and it also covers TWA0003 because both diagnostics share this method. `ApplyConditionTo.CurrentValidator` would make that skip too wide when `NotEmpty` is not the validator the condition attaches to. Nothing here passes that argument. A block-form `When` around `RuleFor` is outside the chain, so this skip does not see it. That is a further hole, and it is not a counterexample to the chained trigger.

Status: complete
