# M0 requirements — Journal Reader and Diagnostic Utility

Assignment 006 supersedes the former Journal Inventory Utility scope.

| Area | Requirement |
|---|---|
| Discovery | Discover top-level journals in the configured directory. Use the timestamp and numerical part in the filename as the ordering key. Diagnose malformed journal filenames and ambiguous keys. |
| Eligibility | Process older journals even without a terminal `Shutdown`. Check only the newest journal for a final non-empty `Shutdown` record using tail reads. Support LF, CRLF, ordinary trailing whitespace, and a terminal record without a newline. Defer the newest otherwise. Eligible empty and header-only journals are valid input. |
| Streaming | Read with bounded buffering and preserve one-based physical line positions, source filenames, event names, usable timestamps, and complete JSON payloads. Expose unfamiliar events and preserve exact values in the JSON payload. |
| Diagnostics | Skip malformed individual records where safe and report their locations. Keep readable events with unusable timestamps available and diagnose the timestamp. Report file-level failures separately. |
| Console | Report discovered, processed, deferred, and failed journals. Report record counts, event counts, and usable timestamp bounds. Provide bounded inspection for a selected event. |
| Privacy | Use read-only journal access. Keep raw payloads available in the library. The utility excludes text-message payloads from inspection. Use synthetic or sanitized fixtures and validate with the designated demo dataset. |
| Verification | Build and test with .NET 10. Compare demo results to the [discovery baseline](JournalDiscovery.md), accounting for eligibility and any corpus changes. |

Recursive schema inventory, cargo and engineering inventory analysis, station listings, sidecars, persistent state and recovery, HTML reports, live monitoring, historical interpretation, narratives, career segmentation, and campaign reconstruction are outside M0. Persistent historical state is deferred until interpreted results need retention.
