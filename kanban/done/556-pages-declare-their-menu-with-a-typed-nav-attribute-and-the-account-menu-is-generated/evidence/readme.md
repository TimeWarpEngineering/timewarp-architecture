# Evidence

Captured from the in-process web host + Postgres via Playwright headless Chromium (no Aspire AppHost run, per task `## Notes`).

**Capture disclosures:**
- The in-process web host runs without the `api` or `grpc` backend services, so `weather-forecasts-page.png` and `superhero-page.png` show their expected backend-unavailable error banners.
- Several per-page captures (`principals-page.png`, `roles-list-page.png`, `counter-page.png`, `settings-page.png`, `profile-page.png`) were taken before async profile or table loads settled; menu placement and active nav state were already rendered and verified.
- `nav-menu.png` is scrolled to show the expanded `Admin`, `Demos`, and `Developer` categories (`Home` at the top and the lower `Developer` / `External` items are shown in `time-warp-page.png` and `home-page.png`).

- evidence/home-1280.png route / principal signed-in developer+admin look at 1280px sidebar (flat Home, Admin, Demos, Developer, External without the four account pages) and open account menu (Profile, Settings, Agent links, Feedback with page icons above Sign out; theme toggle stays in desktop header)
- evidence/home-360-drawer.png route / principal signed-in developer+admin look at 360px mobile navigation drawer showing the same sidebar list (flat Home, Admin, Demos expanded, Developer, External) without Profile, Settings, Agent links, or Feedback
- evidence/counter-360-account-menu.png route /Counter principal signed-in developer+admin look at 360px open account menu listing Profile, Settings, Agent links, Feedback in Order with page NavIcons above Switch theme (552 narrow placement) and Sign out with zero viewport clipping
- evidence/nav-menu.png route / principal signed-in developer+admin look at 1280px expanded NavMenu sidebar showing Admin, Demos, and Developer items from typed NavGroup declarations without Profile, Settings, Agent links, or Feedback
- evidence/time-warp-page.png route / principal signed-in developer+admin look at 1280px TimeWarpPage shell layout with generated NavMenu sidebar and top app bar
- evidence/profile.png route / principal signed-in developer+admin look at 1280px open Profile account menu listing Profile, Settings, Agent links, and Feedback in Order with page icons above Sign out
- evidence/home-page.png route / principal signed-in developer+admin look at 1280px HomePage rendered as flat NavGroup.Main entry
- evidence/ai-page.png route /Admin/AI principal signed-in developer+admin look at 1280px AiPage with Admin sidebar group open and AI item active
- evidence/feedback-admin-list-page.png route /Admin/Feedback principal signed-in developer+admin look at 1280px FeedbackAdminListPage with Admin sidebar group open and Feedback review active
- evidence/principals-page.png route /Admin/Principals principal signed-in developer+admin look at 1280px PrincipalsPage with Admin sidebar group open and Principals active
- evidence/roles-list-page.png route /Admin/Roles principal signed-in developer+admin look at 1280px RolesListPage with Admin sidebar group open and Roles active
- evidence/authentication-page.png route /Admin/Authentication principal signed-in developer+admin look at 1280px AuthenticationPage with Admin sidebar group open and Authentication active
- evidence/agent-links-page.png route /AgentLinks principal signed-in developer+admin look at 1280px AgentLinksPage moved to Account placement and absent from sidebar
- evidence/settings-page.png route /Settings principal signed-in developer+admin look at 1280px SettingsPage moved to Account placement and absent from sidebar
- evidence/chat-page.png route /Chat principal signed-in developer+admin look at 1280px ChatPage with Demos sidebar group open and Chat active
- evidence/counter-page.png route /Counter principal signed-in developer+admin look at 1280px CounterPage with Demos sidebar group open and Counter active
- evidence/services-page.png route /Services principal signed-in developer+admin look at 1280px ServicesPage with Developer sidebar group open and Services active
- evidence/test-page.png route /Debugger/Test principal signed-in developer+admin look at 1280px TestPage with Developer sidebar group open and Test active
- evidence/design-system-page.png route /DesignSystem principal signed-in developer+admin look at 1280px DesignSystemPage with Developer sidebar group open and Design System active
- evidence/claims-page.png route /Developer/Claims principal signed-in developer+admin look at 1280px ClaimsPage with Developer sidebar group open and Claims active
- evidence/feedback-list-page.png route /Feedback principal signed-in developer+admin look at 1280px FeedbackListPage moved to Account placement and absent from sidebar
- evidence/passkeys-page.png route /Passkeys principal signed-in developer+admin look at 1280px PasskeysPage with Demos sidebar group open and Passkeys active
- evidence/profile-page.png route /Profile principal signed-in developer+admin look at 1280px ProfilePage moved to Account placement and absent from sidebar
- evidence/superhero-page.png route /Superheros principal signed-in developer+admin look at 1280px SuperheroPage with Demos sidebar group open and Superhero active
- evidence/weather-forecasts-page.png route /WeatherForecasts principal signed-in developer+admin look at 1280px WeatherForecastsPage with Demos sidebar group open and Weather active
