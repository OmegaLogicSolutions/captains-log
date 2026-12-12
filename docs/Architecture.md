# M0 architecture — Journal Reader and Diagnostic Utility

Assignment 006 supersedes the Assignment 005 inventory proposal. The solution uses C# and .NET 10, nullable reference types, System.Text.Json, and constructor-based composition. Runtime projects use the standard libraries. The separate test project uses xUnit and the associated test runner and SDK.

| Project | Responsibility |
|---|---|
| `CaptainLog.Journals` | Discover and order journals, determine complete-file eligibility, and stream validated records with source references and diagnostics. |
| `CaptainLog.Diagnostics` | Run the reader against eligible files, report ingestion results, count occurrences, and show bounded samples. |
| `CaptainLog.Tests` | Exercise discovery, eligibility, streaming, failure handling, and diagnostic reporting with synthetic files. |

Discovery assumes one game client per directory and recognizes `Journal.yyyy-MM-ddTHHmmss.part.log`. The timestamp is a wall-clock filename key and the part is a positive integer. Malformed journal-like names and duplicate ordering keys stop ingestion because they can make the latest file uncertain. File metadata and record timestamps play no role in ordering.

The reader searches backward in blocks for the final non-empty line of the newest file and parses that line. It reads eligible files forward in fixed-size chunks and parses UTF-8 JSON one physical line at a time. A usable record is a JSON object with one nonblank string `event`. Missing, ambiguous, and invalid timestamps yield a diagnostic and a null timestamp. Usable timestamps are normalized to UTC. Duplicate non-envelope fields remain in the payload. A cloned JSON element lets consumers retain a record past iteration or access exact number tokens. Reader memory depends on the longest line, and consumers control how many returned records they retain.

The utility aggregates only successfully read files, while printing source diagnostics as they occur. An I/O failure invalidates that file's aggregate contribution and allows other files to be attempted. The first matching records in source order supply examples. Sample selection is case-sensitive, like event counts. A malformed final record yields deferral under the eligibility rule. Whitespace-only physical lines in eligible journals count as rejected records.

M0 has no persistent state or schema inventory. The diagnostic utility can reread eligible journals on each run. Its sample display is intended for local use and can contain private gameplay data. Text-message payloads are excluded from display by the utility. Library consumers receive the original JSON object without field filtering.

See the [usage guide](../README.md) and [engineering standards](EngineeringStandards.md).
