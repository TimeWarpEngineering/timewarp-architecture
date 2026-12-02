# Evidence

Captured from the in-process web host + Postgres via Playwright headless Chromium in `SiteMap_Given_Principals` (no Aspire AppHost run, per task `## Notes`).

- evidence/site-map-page.png route /SiteMap principal signed-in developer+admin look at 1280px Site map page reached via the footer Site map RouteLink, showing breadcrumb Home / Site map, sections grouped in NavGroup declaration order (Main, Account with Feedback listed once, Admin, Demos, Developer, Footer with Site map), each entry's RouteLink title, route, and description, and footer links Feedback + Site map
- evidence/site-map-page-signed-out.png route /SiteMap principal anonymous signed-out look at 1280px Site map page reached via the footer Site map RouteLink, showing only the public destinations grouped under Main (Home) and Footer (Site map) with titles, routes, and descriptions, and the footer showing only the public Site map link
