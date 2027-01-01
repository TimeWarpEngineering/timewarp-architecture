# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cc9301d996fb84ced609fe04433f25fc22d845c1..fa30ce9367e5960141bf769fa251517df8fba5eb
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:80

Violation. The new project is missing from the architecture package model, so the conformance test fails. Trigger (produced): timewarp-architecture.slnx now lists source/libraries/timewarp-mail/timewarp-mail.csproj. Solution_Given_.Check_Should_FindNoRefusedEdge calls FindPackageByBoundName for every solution project and asserts the result is not null, and no package is bound to timewarp-mail. The new project edges (web-application -> timewarp-mail, web-server -> timewarp-mail, timewarp-mail -> timewarp-modules) are also absent from AllowedEdges. Impact: the architecture-conformance-tests project goes red, and the enforced dependency model does not cover the new library. The recorded Results do not list this test. Found by reading the test and the model; no command was run. Fix: add new("Mail", "Libraries", "timewarp-mail") to Packages. Add AllowedEdges WebApplication -> Mail and WebServer -> Mail with PlatformBasis, and Mail -> Modules with the basis the other library edges use. Run ./bin/dev test --project architecture-conformance-tests and record the result in work.md. Recurrence: this test is the existing check; it only needs to be run when a project is added.

### M2 — Severity: suggestion — Status: open

- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:302

Opportunity. IsExcludedTree lists source/libraries/timewarp-identity, timewarp-402 and timewarp-modules, in both the prefix checks and the exact-path checks, but not timewarp-mail. Trigger (produced): dev build now scans the mail library as if it were shipped app source, although template.json excludes it from generated apps. Impact: there is no failure today because the library has no suppressions. The first suppression added there would demand an entry in the shipped inventory for a file no generated app has. Fix: add source/libraries/timewarp-mail/ to the prefix list and source/libraries/timewarp-mail to the exact-path list. Recurrence: a dev-cli test that every source/libraries exclusion in template.json is also excluded here.

### M3 — Severity: nit — Status: open

- Location: AGENTS.md:46

Opportunity (documentation drift). The change raises the set to 13 packages and 12 platform pins and updates some of the prose, but leaves the old counts elsewhere. Trigger (produced): pins still say 11 in AGENTS.md:46, documentation/developer/guides/releasing.md:16 and timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:100. Packages still say 12 in releasing.md:13, 80 and 98, in the 'Twelve packages' sentence under 'Packable set', in .github/workflows/workflow.yml:11, 50, 58, 175 and 223, and in tools/dev-cli at endpoints/workflow-command.cs:58, endpoints/workflow-template-packages.cs:11, endpoints/workflow-template-release.cs:16, endpoints/workflow-template-repository.cs:33 and services/workflow-path-classes.cs:44. releasing.md:68 says 11 packages under source/ and is now 12. Impact: agents and maintainers read a wrong release set size. Fix: update the counts, or better, drop the number and say 'the packable set' and 'the platform pins'. Recurrence: removing the literal counts from prose; release-packages-tests and PlatformPinCount already hold the real numbers.

### M4 — Severity: nit — Status: open

- Location: source/libraries/timewarp-mail/mail-options.cs:1

Opportunity. The Purpose and Design regions do not describe the new FromAddress and FromDisplayName settings. Trigger (produced): Purpose still lists only the sender, the pickup directory and the public origin. Impact: a reader cannot tell that From belongs to options by decision, that the setters reject line breaks, or that the development sender ignores FromAddress and always writes no-reply@localhost. Fix: add those three facts to the regions. Recurrence: none beyond the region convention.

### M5 — Severity: nit — Status: open

- Location: source/container-apps/web/platform/mail/non-transactional-send-guard-tests.cs:36

Opportunity. The moved EmailMessage tests and the new header and memory-store tests sit in the class NonTransactionalSendGuard_Given_. Trigger (produced): a filtered run such as --filter-class EmailMessage selects nothing, and the file's Design region still describes only the unsubscribe guard. Impact: the message-validation coverage is hard to find and to run alone. Fix: put the message and store tests in their own registered test classes, in this file or in a sibling runfile, and update the Design region to match. Recurrence: none needed.

### M6 — Severity: nit — Status: wontfix

- Location: source/libraries/timewarp-mail/mail-options.cs:23

Violation, constructed. An empty FromAddress or FromDisplayName throws during options binding instead of meaning unset. The setters call EmailMessage.Header, which rejects blank values as well as CR and LF. Trigger (constructed): Mail:FromAddress set to an empty string; the web-server appsettings files do not set that key. Impact: reading MailOptions would throw in HttpAppBaseUrlAccessor's constructor, so feedback handlers could not be resolved and a filing would fail instead of reporting the mail as not sent. Fix: reject only CR and LF and treat blank as unset, as PickupDirectory does. Recurrence: a binding test with an empty value. Constructed trigger, recorded once; does not block. Task 726-003 is the natural place for it because it covers the From settings for the live adapters.

## Reviewer notes

Reviewed the full diff from the merge base to fa30ce936, the moved and new mail files, the three feedback send paths, program.cs registration, the template, packaging and pin changes, the tests, and the recorded Results. The review compared them with the task, the restatement, and RFC 726 decisions 2 and 6.

The product code matches the spec. EmailMessage snapshots its collections, keeps the bare address guard, rejects CR and LF in header fields, and rejects the reserved and List-Unsubscribe custom headers. SendAsync returns a status and message id, and the development pickup writes the same id it returns. TrySendCopyAsync and the shared FeedbackFilerMail.TrySendAsync behind replies and status changes return true only for Accepted, with tests for Fenced and Suppressed. The stores are in-memory and report IsDurable false. HttpAppBaseUrlAccessor and its registration stay in the host. The project file takes only TimeWarp.Modules and two extension packages. The new PrivateMailData classification is erased by the host's fallback redactor, and the redaction test covers it.

The gap is in repository enforcement. The project was added to the solution without updating the architecture package model, so the conformance test will fail (M1), and the validation record does not include that test. The analyzer-exception exclusion list also misses the library (M2). M3 to M5 are count drift, incomplete regions and test placement. M6 is a constructed trigger recorded as wontfix.

No targeted command was run to confirm a bug; M1 follows directly from the test's assertion and the model's package list.
