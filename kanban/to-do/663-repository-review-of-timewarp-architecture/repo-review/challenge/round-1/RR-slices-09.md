# RR-slices-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-slices-09 against the review standard, the finding text, and the cited code. Reading those sources first.

The finding says both feedback lists load full items and threads to show a title and a status. I'll read those queries and what the lists actually display.

RR-slices-09 Revise

The extra read is real. The written claim treats both lists as a full-table load of a title and a status, and that projection would drop columns the list contracts return.

Trigger (produced). Opening `/Feedback` calls `ListMyFeedback` with no search (`FeedbackListPage.razor:55`), which calls `ListByOwnerAsync` (`list-my-feedback-handler-application.cs:45-47`). The admin grid calls `ListAllAsync` for one page (`list-feedback-handler-application.cs:90-105`). Both store methods materialize `FeedbackItem` (`ef-feedback-store-infrastructure.cs:74-78`, `:127-131`).

`FeedbackActivity` is `OwnsMany` on `feedback_activity` (`feedback-item-entity-type-configuration.g.cs:31-33`). EF Core includes an owned collection when the owner is queried, including a separate table, and neither query projects or calls `IgnoreAutoIncludes`. `Body` is a required column of at most 8000 characters on `feedback_items`; a reply body is at most 4000 (`feedback-items-model.cs:30`, `:43`). The filer handler copies id, kind, title, filed time, and status (`list-my-feedback-handler-application.cs:57-63`). The admin handler also copies owner, severity, last activity, app version, and page path (`list-feedback-handler-application.cs:112-123`). Neither copies `Body` or `Activity`. The filer page renders title, kind, and status (`FeedbackListPage.razor:535-537`). The admin grid also renders severity, filed time, and owner.

The filer query has no `Skip` or `Take`. A non-blank search keeps matching titles only after that load (`list-my-feedback-handler-application.cs:49-54`). The administrator query applies status, kind, severity, dates, `ActivityFrom`, and `lower(title) LIKE` in SQL, then `Skip`/`Take` (`ef-feedback-store-infrastructure.cs:87-131`). Page size defaults to 25 and is capped at 100 (`list-feedback-contracts.cs:51-52`). `CountAsync` counts rows before that page is materialized.

Counterexamples. `AppVersionAndPagePath_Should_ReachTheAdminListAndDetail` requires those two fields on the admin list item (`feedback-owner-name-tests.cs:286-300`). `ActivityFrom_Should_ReturnAnOldItemOnlyAfterAFilerReply` requires `LastActivityAt` on that same item (`feedback-admin-tests.cs:422-429`). The list contract Design records them for a poller and an intake tool (`list-feedback-contracts.cs:28-33`). A projection of the title and the status drops those fields. The store Design already treats this table as small enough for an in-memory sort of an admin match set (`ef-feedback-store-infrastructure.cs:16-19`), so the slowdown stays a hypothesis.

Corrected claim: **Opportunity.** Each feedback list materializes whole `FeedbackItem` rows, so the rows it returns include the body and the owned thread, and neither list response reads those.

Trigger (produced). A signed-in filer opens `/Feedback`, and the store loads every item that principal owns. An administrator refreshes the grid, and the store loads one SQL page of whole items. A filer search still loads every owned row, then filters titles in memory.

Impact (hypothesis). Every such list reads the body column and `feedback_activity` for the items it returns. A long thread multiplies that read. EF command logging on a seeded database would show that SQL. The store Design already accepts a small table.

Fix. In the store queries, project the columns each list contract returns and leave out `Body` and `Activity`. Keep the administrator filter, search, sort, and page in SQL. Move the filer's title search into that same `lower(title)` form. Keep filed time on the filer item, and keep owner, severity, last activity, app version, and page path on the admin item.

Recurrence. A test that both list commands leave `feedback_activity` untouched and do not select the item body.

ORACLE_RESULT: Done

Status: complete
