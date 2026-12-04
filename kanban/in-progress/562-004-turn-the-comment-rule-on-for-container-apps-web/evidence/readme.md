# Evidence

Captured with playwright-cli against this worktree's isolated AppHost. web-server served the SPA at `http://localhost:35491`. Settings, Passkeys, and Admin/AI redirect to sign-in for an anonymous visitor.

- evidence/home-page.png route / principal anonymous signed-out visitor look at the public welcome page, the account strip, and the primary nav
- evidence/login-page.png route /Login principal anonymous signed-out visitor look at the passkey sign-in card
- evidence/logout-page.png route /Logout principal anonymous signed-out visitor look at the signed-out card
- evidence/settings-page.png route /Settings principal anonymous signed-out visitor look at the sign-in page the route redirects to
- evidence/passkeys-page.png route /Passkeys principal anonymous signed-out visitor look at the sign-in page the route redirects to
- evidence/ai-page.png route /Admin/AI principal anonymous signed-out visitor look at the sign-in page the route redirects to
