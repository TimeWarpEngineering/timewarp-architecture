# Generate the initial PostgreSQL migration from each app's model and consolidate template migrations

## Description

EF migrations record a fixed schema. A template option or a slice removed before initialization can change an app's model, yet inherited migrations still create the original tables. The template's own database is disposable development data. Generated apps need a durable history from their first schema onward.

## Checklist

- [ ] Exclude the template's migration chain and snapshot from generated apps. Scaffold one initial migration and snapshot from the resolved app model after instantiation as part of the supported setup flow. Keep PostgreSQL-disabled apps free of this step.
- [ ] Make initialization safe to repeat. Preserve existing app migrations, data and normal incremental migration creation. Ensure local Aspire startup and deployment SQL work from a fresh app without requiring an earlier local run.
- [ ] Consolidate the template's own development migrations into one current baseline. Check whether tooling requires keeping that baseline in source. Provide a repeatable refresh procedure after model changes and explain how to handle an existing disposable dev database. Never automatically reset a user's database or rewrite an app's history.
- [ ] Document setup, which files to commit, subsequent migrations and the template-only refresh workflow.
- [ ] Add regression coverage proving schema and snapshot match the generated model, including a model with a table omitted, repeat initialization, a subsequent migration and PostgreSQL disabled. Verify fresh database creation and idempotent deployment SQL. Run repository gates including dev template-smoke --matrix.

## Session

- Created: 01a2a38b-51ff-7992-8da8-7e8156348f84 (2026-12-23)
