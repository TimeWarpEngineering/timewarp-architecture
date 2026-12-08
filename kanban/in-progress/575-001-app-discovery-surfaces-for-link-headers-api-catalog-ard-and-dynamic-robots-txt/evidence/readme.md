# Evidence — task 575-001

- evidence/app.png route / principal anonymous (signed out) look at the shell rendering unchanged after App.razor gained `<link rel="ai-catalog" href="/.well-known/ai-catalog.json" type="application/json">` in the head (the tag is not visible; Playwright `document.querySelector('link[rel=ai-catalog]')` returns it)
