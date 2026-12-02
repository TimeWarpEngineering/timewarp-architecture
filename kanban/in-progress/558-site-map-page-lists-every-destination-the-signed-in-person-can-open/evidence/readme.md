# Evidence

Captured from the in-process web host + Postgres via Playwright headless Chromium in `SiteMap_Given_Principals` (no Aspire AppHost run, per task `## Notes`).

- evidence/site-map-page.png route /SiteMap principal signed-in developer+admin look at 1280x2305 full-height Site map page reached via the footer Site map RouteLink, showing breadcrumb Home / Site map, all six sections in NavGroup declaration order with reader-facing headings (General, Account with Feedback listed once, Admin, Demos, Developer, Resources with Site map), each entry's RouteLink title, route, and description, and footer links Feedback + Site map
- evidence/site-map-page-signed-out.png route /SiteMap principal anonymous signed-out look at 1280x800 Site map page reached via the footer Site map RouteLink, showing only the public destinations grouped under General (Home) and Resources (Site map) with titles, routes, and descriptions, and the footer showing only the public Site map link
