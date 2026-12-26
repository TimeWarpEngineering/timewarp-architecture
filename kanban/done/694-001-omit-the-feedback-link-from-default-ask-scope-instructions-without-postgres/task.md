# Omit the Feedback link from default Ask scope instructions without Postgres

Lands-with: 694

## Description

With a host chat key, InstructionsOnly mode and empty stored instructions, AnswerScope.InstructionsFor suggests /Feedback even when the generated app has no such page. The shared TimeWarp.Identity package has no postgres flag. Supply the variant default in the app and keep the measured wording for apps with Feedback.

## Checklist

- [x] Omit the Feedback clause from the NoPostgres relay default and the DefaultScopeInstructions returned by GetSiteSettings and UpdateAssistantScopeInstructions.
- [x] Keep explicit site instructions and the Postgres default unchanged.
- [x] Test both variants for agreement between the relay and settings, including reset to empty. Expect /Feedback only in the Postgres default.

## Notes

Task 694 round 1 M3. See ScopeInstructionsRules.Default and task 509 for the measured wording.
