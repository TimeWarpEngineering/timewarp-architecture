# Add CSV and Excel import and export

Lands-with: 731

## Description

Add the CSV and Excel pipeline task 731 resolved, on top of `CsvFormula`, `ImportPreviewToken`, and `IBlobStore`. Do not re-open the RFC. Locate it with `find kanban -type f -path '*/731-rfc-shared-blob-storage-document-import-export-pipeline/rfc/rfc.md'` (exactly one match). Decision 3 and Decision 4, as refined, are binding.

Re-check the license on the pinned version before the `PackageReference` lands. Accept Sep, SpreadCheetah, and Sylvan.Data.Excel only while that pin is MIT. Do not pin a PDF library. Do not use Sylvan.Data.Excel's writer. Do not add CsvHelper, MiniExcel, ClosedXML, ExcelDataReader, or DocumentFormat.OpenXml as the feature API.

## Checklist

- [ ] Pin Sep, SpreadCheetah, and Sylvan.Data.Excel. Set `SepWriterOptions.Escape` and `SepReaderOptions.Unescape` to true. Sep's defaults for both are false
- [ ] Write `.xlsx` with SpreadCheetah. Read `.xlsx` with Sylvan.Data.Excel only after the ZIP signature, `[Content_Types].xml`, and `xl/workbook.xml` are present. Reject `word/`, `xl/vbaProject.bin`, and `.xlsb`. Cap entry count, uncompressed size, and shared strings
- [ ] CSV text uses `CsvFormula`. Excel writes untrusted text as strings, never formulas, and does not add the apostrophe. Typed numeric cells stay numbers. One test covers quoted delimiters, embedded newlines, and formula prefixes together
- [ ] Before a CSV object is stored, reject bytes that contain a NUL or that start with an html, script, or svg prefix. That signature policy is the same plain-text rule as `text/plain`, and `CsvFormula` does not implement it. Rejection tests cover a NUL and each of those prefixes
- [ ] The separator, culture, calendar, language, and time zone are explicit arguments. Do not read `CultureInfo.CurrentCulture`. Do not add a second `RecipientPreferences` type
- [ ] Preview yields rows with `IAsyncEnumerable` and writes no destination rows. Under 5 MiB and 10,000 data rows it stores a pending blob the feature can sweep and returns `ImportPreviewToken` (actor, lowercase SHA-256 digest, mapping string, expiry). Destination concurrency versions go in the mapping string. Apply reads that object and commits the ticked set in one transaction
- [ ] Over either threshold, while task 728 has no worker, return a problem and store nothing. Diagnostics keep the first 100 problems and a total count

## Notes

`ImportPreviewToken` and `CsvFormula` already live in `source/container-apps/web/platform/documents`. This task adds the packages and the feature that calls them. A file digest does not cover database rows.
