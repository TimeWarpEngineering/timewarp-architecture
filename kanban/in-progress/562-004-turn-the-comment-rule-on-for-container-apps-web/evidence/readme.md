# Evidence

Captured with playwright-cli against this worktree's isolated AppHost. web-server served the SPA at `http://localhost:40761`. Settings, Passkeys, and Admin/AI redirect to sign-in for an anonymous visitor.

- evidence/home.png route / principal anonymous signed-out visitor look at the public welcome page, the account strip, and the primary nav
- evidence/login.png route /Login principal anonymous signed-out visitor look at the passkey sign-in card
- evidence/logout.png route /Logout principal anonymous signed-out visitor look at the signed-out card
- evidence/settings.png route /Settings principal anonymous signed-out visitor look at the sign-in page the route redirects to
- evidence/passkeys.png route /Passkeys principal anonymous signed-out visitor look at the sign-in page the route redirects to
- evidence/admin-ai.png route /Admin/AI principal anonymous signed-out visitor look at the sign-in page the route redirects to
