# Evidence for task 577

Captured from the isolated AppHost (`aspire run --isolated`, Development) with playwright-cli. Ingress was `https://localhost:30286` because another worktree already held `63610`. Signed in with a new passkey. That account's display name is Member. It is the first principal in that database, so it is Administrator, and Developer was added so `/DesignSystem/user-card` would open.

- evidence/home.png route / principal Member look at the sidebar user card at the bottom of the full nav, showing the profile picture beside the name
- evidence/home-user-card.png route / principal Member look at the 32px profile picture in the sidebar user card
- evidence/home-nav-rail.png route / principal Member look at the same picture centered in the 68px nav rail
- evidence/design-system-user-card.png route /DesignSystem/user-card principal Member look at the initials rows and the photo row of the user card sample
