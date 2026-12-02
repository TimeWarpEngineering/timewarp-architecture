# Evidence

Captured from the in-process web host + Postgres via Playwright headless Chromium in `NarrowShell_Given_PhoneAndDesktop` (no Aspire AppHost run, per task `## Notes`).

- evidence/time-warp-page.png route / principal signed-in developer+admin look at 1280px TimeWarpPage shell footer showing the render mode badge on the left followed by the registry-driven Feedback link and version button on the right, with Feedback omitted from the sidebar
- evidence/footer-1280-signed-out.png route / principal anonymous signed-out look at 1280px shell footer omitting the link row when no footer pages are permitted while keeping the render mode badge in its left corner
- evidence/footer-360-signed-in.png route / principal signed-in developer+admin look at 360px shell footer showing the render mode badge and Feedback link with zero horizontal overflow and no content overlap
- evidence/footer-360-signed-out.png route / principal anonymous signed-out look at 360px shell footer omitting the link row while keeping the render mode badge in its left corner with zero horizontal overflow
- evidence/feedback-list-page.png route /Feedback principal signed-in developer+admin look at 1280px FeedbackListPage reached by clicking the footer Feedback RouteLink (dispatched via RouteState.ChangeRoute), with the footer link and breadcrumb rendered cleanly
