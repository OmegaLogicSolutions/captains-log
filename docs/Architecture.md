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

## M1A and M1B — CaptainLog.Chronicle

The new console consumes the same public M0 library as diagnostics. Processor checks discovery, takes an exclusive output lock and streams unseen eligible files. Interpreter associates accounts, careers and dates. VesselProfiles observes identity and display information. Occupancy tracks control separately. LocationContext handles proximity and confirmed transitions, passing the preceding system to TravelInterpreter. Interpreter finalizes a day and requests its presentation without embedding HTML generation in the persistent model. Day summarizes the current route once per projection. Totals.Include merges counts, distance, distinct membership and vessel mileage for both display and finalization. Report owns deterministic prose and HTML. Finalized entries store rendered daily fragments alongside evidence references with full UTC timestamps, source filenames, physical lines and applicable vessel IDs. These references stay out of the rendered itinerary. Wording changes to finished days require a rebuild.

### Persistence and recovery

Assignment 007A requires an explicit rebuild of version 1. One local version-2 history.json holds the filename ledger, multipart cursor and isolated career records. Each contains breadcrumbs, fleet, finalized totals and entries, and the open day. This avoids coordinating separate commits when one file spans careers. Costs include loading the full derived history and rewriting it on changes. No raw archive or database is needed.

A run stages reports, flushes the replacement snapshot and renames it in the same directory before publishing HTML. Use a private local filesystem supporting atomic replacement. An interruption before commit leaves the old ledger authoritative. After commit, rerunning repairs missing or stale reports without replay. Generated reports for careers absent after a rebuild move to chronicle.html.previous. Temporary files may remain after interruption. Keep backups before rebuilding. Empty rebuilds with no eligible sources fail. Edited sources with the same filename are ignored. Earlier newly discovered files require a full rebuild to preserve ordering.

### Evidence and limitations

- A matching identity and first NewCommander in the same execution before travel share initialization. Subsequent NewCommander records reset context. Require FID and name to identify a career. Only matching multipart continuations inherit identity without identification.
- Use the first valid timestamp from identification onward per career and filename timestamp group. Later parts with that filename timestamp continue the execution. Use the host timezone and its historical rules. Changes of timezone or travel between timezones cannot be reconstructed. Keep the same timezone across runs for reproducibility. Skip undated travel before a valid execution anchor with diagnostics. Later missing times remain unavailable. The last valid timestamp includes shutdown.
- First or changed observed system names establish visits without inferred jumps. Every FSDJump and CarrierJump preserves arrival evidence. Match system names case-insensitively. Missing system names cannot contribute to distinct counts. Docking, undocking, supercruise transitions, touchdown and liftoff supply location context. Context can be incomplete across gaps.
- Ship IDs are career-local. LoadGame, Loadout, boarding, naming and shipyard events provide identity. Passenger, on-foot and carrier travel do not earn personal vessel mileage. Missing distance contributes no mileage and is explicitly flagged. These are journal-derived results only.
- LoadGame, shipyard selection and boarding establish control. Loadout, naming and stored-ship observations update profiles independently. After death, explicit rebuy followed by a matching ship ID on the next loadout restores control. Model tokens, localized model names, ship names and callsigns remain distinct. Plain alphabetic model tokens use normalized capitalization when no localization exists. More complex unknown tokens display as unknown models.
- Player-controlled LaunchSRV or LaunchVessel establishes control immediately. Preserve the parent through deployment and walking. A matching DockSRV returns control from the auxiliary to the known parent. Independent landings can identify the parent while the pilot remains deployed. Without evidence, leave attribution unset. The model tracks one deployment and recognizes the observed Scarab and Nomad model tokens on startup.
- ApproachBody establishes proximity. Landing and on-foot surface evidence are separate. LeaveBody clears matching proximity. SupercruiseEntry and StartJump alone do not end proximity. Confirmed jumps and authoritative new locations invalidate prior planetary context. Routine supercruise and undocking records alone no longer generate daily entries.
