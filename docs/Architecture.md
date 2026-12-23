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

Assignment 007A requires an explicit rebuild of version 1. One local history.json (version 13 as of Assignment 012B2) holds the filename ledger, multipart cursor and isolated career records. Each contains breadcrumbs, fleet, finalized totals and entries, and the open day. This avoids coordinating separate commits when one file spans careers. Costs include loading the full derived history and rewriting it on changes. No raw archive or database is needed.

A run stages reports, flushes the replacement snapshot and renames it in the same directory before publishing HTML. Use a private local filesystem supporting atomic replacement. An interruption before commit leaves the old ledger authoritative. After commit, rerunning repairs missing or stale reports without replay. Generated reports for careers absent after a rebuild move to chronicle.html.previous. Temporary files may remain after interruption. Keep backups before rebuilding. Empty rebuilds with no eligible sources fail. Edited sources with the same filename are ignored. Earlier newly discovered files require a full rebuild to preserve ordering.

### Evidence and limitations

- A matching identity and first NewCommander in the same execution before travel share initialization. Subsequent NewCommander records reset context. Require FID and name to identify a career. Only matching multipart continuations inherit identity without identification.
- Use the first valid timestamp from identification onward per career and filename timestamp group. Later parts with that filename timestamp continue the execution. Use the host timezone and its historical rules. Changes of timezone or travel between timezones cannot be reconstructed. Keep the same timezone across runs for reproducibility. Skip undated travel before a valid execution anchor with diagnostics. Later missing times remain unavailable. The last valid timestamp includes shutdown.
- First or changed observed system names establish visits without inferred jumps. Every FSDJump and CarrierJump preserves arrival evidence. Match system names case-insensitively. Missing system names cannot contribute to distinct counts. Docking, undocking, supercruise transitions, touchdown and liftoff supply location context. Context can be incomplete across gaps.
- Ship IDs are career-local. LoadGame, Loadout, boarding, naming and shipyard events provide identity. Passenger, on-foot and carrier travel do not earn personal vessel mileage. Missing distance contributes no mileage and is explicitly flagged. These are journal-derived results only.
- LoadGame, shipyard selection and boarding establish control. Loadout, naming and stored-ship observations update profiles independently. After death, explicit rebuy followed by a matching ship ID on the next loadout restores control. Model tokens, localized model names, ship names and callsigns remain distinct. Plain alphabetic model tokens use normalized capitalization when no localization exists. More complex unknown tokens display as unknown models.
- Player-controlled LaunchSRV or LaunchVessel establishes control immediately. Preserve the parent through deployment and walking. A matching DockSRV returns control from the auxiliary to the known parent. Independent landings can identify the parent while the pilot remains deployed. Without evidence, leave attribution unset. The model tracks one deployment and recognizes the observed Scarab and Nomad model tokens on startup.
- ApproachBody establishes proximity. Landing and on-foot surface evidence are separate. LeaveBody clears matching proximity. SupercruiseEntry and StartJump alone do not end proximity. Confirmed jumps and authoritative new locations invalidate prior planetary context. Routine supercruise and undocking records alone no longer generate daily entries.

## M1C through M1E — Assignments 008 and 008A

The [activity interpretation notes](Assignment008A.md) describe evidence, reference counts and limitations. The implementation keeps the same ingestion, complete-file ledger, career boundaries, day rollover, travel path and atomic replacement.

- Interpreter observes vessel descriptions, reads the activity against pre-transition occupancy, then applies control and location transitions. This order preserves the ship involved in a death. ActivityInterpreter shares one evidence writer across progression, vessel, freight and combat interpretation. Partial files separate the freight and combat rules without introducing a plugin lifecycle.
- The open day retains interpreted facts in journal order. Each activity records the number of preceding route entries. This preserves chronology even with equal or unavailable timestamps. Day.Summarize feeds each fact directly to Accomplishments.Record for daily and applicable vessel totals. Totals.Include merges additive measures, materials and ordered service histories. Rendering adds open totals to a fresh copy. Only rollover commits a day.
- ActivityBlock.Consolidate resolves same-day supplier references by source before scanning for contiguous blocks. Grouping a whole day by key would move later work ahead of intervening activities. The extra pass over the open day lets later destinations explain earlier procurement while preserving the original sequence. ActivityNarrative and ActivityReport share these temporary blocks. Block summaries use the same measures as the daily statistics and never feed cumulative totals.
- Career-local context retains market observations, pending purchase hints, the active zone drop and per-slot engineering evidence. A drop's filename and line identify a visit. A craft source identifies a continuous module and blueprint sequence. Slot changes invalidate that evidence. These are conservative evidence boundaries, without an inventory or ship configuration simulator.
- Finalized entries retain HTML and source pointers. Service history retains vessel changes. The working day and context survive restarts without an archive of all activity objects. Profile IDs use career-local vessel numbers in each standalone document. A shared auxiliary has one canonical profile and additional parent links.

Version 4 requires an explicit rebuild because earlier snapshots lack evidence needed for consolidation and contain already rendered days. Keep a backup when older sources might be unavailable. The single atomic commit point, eligibility rules and report recovery behavior are unchanged. No dependencies or projects were added to the solution.

## M1F — Exploration and historical links

Assignment 009 uses snapshot version 5. Back up existing output and explicitly rebuild versions 1–4. Earlier finalized HTML lacks navigation targets and earlier state lacks discovery evidence. The processor still commits the ledger, working days and isolated careers in one atomic snapshot.

ExplorationInterpreter reads pre-transition occupancy alongside the other activity interpreters. A career owns its ExplorationLog. SystemSurvey keeps population evidence, a bit mask per identified body, selected names for landable bodies, and flags for issued awards. The interpreter evaluates coverage when facts arrive. This allows a later scan to finish an earlier mapping or visitation set without replaying old files or editing earlier days. Separate sets track completed specimen identities, species and destination visits. The log also maintains total landings by career and primary ship. All these facts reset with a new career.

Findings enter the existing working day. Accomplishments aggregates them before activity consolidation. The primary ship remains the common context for surface work. Independent Commander-only sales use the existing credit measures. ExplorationReport renders individual findings within chronological blocks and projects cumulative statistics from the log and totals. TravelInterpreter compares eligible observations with the current records, keeping only the winning value, evidence and historical context for each metric.

Service records now carry the source and historical label. Rendered anchors use the UTF-8 filename encoded as hexadecimal plus the physical line. A report can resolve its own links offline, including events with identical times. The browser opens ancestor details elements before scrolling. Vessel profiles retain their ShipID targets. Combat presentation groups adjacent blocks without changing engagement identity.

Snapshot growth follows the distinct systems, bodies, completed specimens, service history and finalized report size. Storing compact membership and coverage facts costs more than aggregate counters but allows exact repeat checks for stable identifiers. Full scans, sample positions and a permanent activity stream are unnecessary. See [Assignment 009](Assignment009.md) for observed costs, inference limits and statistic definitions.

## Assignment 009A — Historical indexes and presentation

Snapshot version 6 adds a per-career noteworthy encounter list, expanded body name matching and an engineering session source. Explicitly rebuild older snapshots with the complete available input. Version 5 has neither category-specific references nor matching body targets in finalized HTML. Reconstructing an index from rendered text would couple persistence to wording and lose reliable source identity.

The interpreter registers the category, observed system and body labels and journal source only when it first sets a body's noteworthy flag. ExplorationReport orders those observations within each category and derives its index count from the linked rows. A source anchor in the daily body list uses the same identifier scheme as the route. No scan payload, external service or historical HTML parser is required. Day and vessel findings continue through Accomplishments.

ExplorationLog resolves name-only observations within their career and system. It promotes a unique matching name key when a stable ID arrives and updates dependent analysis keys. Body names are retained for reverse matching across sessions. Distinct numeric IDs remain distinct. Missing names or conflicting evidence can leave unmatched observations. Travel keeps its existing exact system set. The immutable historical report retains the labels known at the time of recognition.

Engineering tracks slot continuity separately from the current work session. A named recipe may span grade-specific IDs. The session source separates work across travel, docking, reloads and intervening activities without resetting the last completed grade. Only consecutive matching modifications form a displayed range. Cumulative construction grouping projects existing per-market totals into sorted system and project sections. Neither presentation contributes events back to the totals.

See [Assignment 009A](Assignment009A.md) for the evidence review and regression comparison.

## Assignment 010 — Desktop host and local publication

CaptainLog.Desktop is a Windows Forms WinExe for net10.0-windows. It references the existing Chronicle executable assembly through friend access, as the tests do. This keeps one CLI entry point and one processor implementation without moving historical models into a new public library. The tradeoff is a build-time dependency on the CLI assembly. Forms, shell folder lookup, browser and Explorer launching stay in Desktop. The CLI and journal library retain their existing targets.

The form resolves FOLDERID_SavedGames with SHGetKnownFolderPath and obtains Documents through Environment.SpecialFolder. DesktopSettings keeps directories and last success separately in local application data. ChronicleWorkspace rejects an unconfirmed rebuild. The UI runs synchronous processing on a worker, disables conflicting commands and updates status on return. The existing exclusive output lease protects against concurrent processes including the CLI. ChronicleFile lists marked reports in the established per-career directories. It uses the unique directory label, including suffixes created by career resets.

ChroniclePaths checks folder separation and rejects redirects at managed output entries. Processor stages reconstruction, then copies and flushes the previous snapshot under a unique backups name before committing a rebuild. There is no automatic rebuild on incompatibility. Backup or reconstruction failures before commit leave the old ledger authoritative. Report publication remains after the atomic snapshot commit. A failure there calls for a normal update to regenerate the views. Recovery instructions are in the [alpha guide](AlphaGuide.txt).

The desktop header and footer read the same embedded PNG bytes used by the HTML renderer. The icon is compiled into the Windows executable. New daily fragments carry a service marker and precise source anchors. For pre-desktop version 6 fragments the renderer uses retained evidence to add day-level targets outside the unchanged fragment for previously unlinked service events. One day remains one sortable child. Earlier precise links continue to work. The historical model and snapshot version stayed unchanged in Assignment 010.

## Assignment 011

Version 7 adds a mission index per career, a short-lived same-ship refinery balance, working activity details and aggregate supporting transactions. Finalization retains rendered days and cumulative measures with navigation sources. Prior acceptance evidence travels with each relevant working activity so later observations cannot rewrite earlier details. Version 6 lacks the underlying activity evidence even when its JSON can be parsed. Explicitly rebuild from available journals with backup. See [coverage and validation](Assignment011.md).

## Assignment 011A

Version 8 keeps original mission objectives and working-day supporting references. The renderer now selects significant survey runs separately from aggregation. Stored day HTML cannot be regenerated consistently from version 7 totals. Use the protected Full Rebuild workflow for all prior versions. See [refinement and validation](Assignment011A.md).

## Assignment 012

Snapshot 9 adds claim and goal dictionaries inside each Career. ActivityInterpreter reads journal evidence, GoalPeriod folds snapshots, and CampaignReport projects the result alongside existing accomplishment totals. Construction site references are keyed by market so the claim can resolve after earlier deliveries. Only the existing freight and reward paths write activity measures.

An append-only entry position identifies a gameplay day even if two dates repeat. The open day uses the next position. Report.Complete stores an insertion marker, and Report.Render fills it from qualifying profiles before chronological display sorting. This supports late qualification without rewriting frozen narratives or retaining raw events. A day with only pending evidence stays hidden until linked. Reordering persisted entries would invalidate the index and requires reconstruction. Versions through 8 lack both evidence and insertion points. Keep explicit Full Rebuild, backup and atomic replacement. See [evidence and validation](Assignment012.md).

## Assignment 012A

Snapshot 10 introduced typed location slots. Snapshot 11 requires a protected rebuild of earlier histories for the corrected frozen hauling and materials sections, structured mission destinations and per-period completion and final standing evidence. It stores typed location slots in finalized HTML. Report.Render resolves only the renderer's slots in a single pass after assembling the report. Slot contents are escaped journal labels. Resolution uses the explicit address when present, then a unique observed address within the career, then exact name when an address is unavailable. Conflicting observations disable address inference. Markets use MarketID alone. Friendly names enter only as HTML-encoded output. Aggregation and grouping use the original evidence. The optional reference is validated under the output lock before processing and is backed up beside the previous snapshot on rebuild.

Version 9 stored rendered phrases without these boundaries, lacked top-group evidence and could not regroup finalized activity runs. Editing prose by matching names could alter unrelated text and cannot disambiguate projects. Reconstruct once from journals with the protected Full Rebuild workflow. No raw archive or automatic conversion. The maximum observed career timestamp for expiry is separate from the previous event time used for gameplay days. See [Assignment 012A](Assignment012A.md).

## Assignment 012B

Report.Complete builds a single ordered list of PresentationGroup objects per gameplay day. ActivityBlock still identifies the underlying runs, supporting items and incidental observations. PresentationGroup compares adjacent blocks using a small compatibility policy, preserving the ordered parts. A transient overview combines their existing measures for prose and headings. Only the original day supplies persistent totals. Combat no longer scans ahead in its renderer. Details use the same groups and can retain distinct vessel, mission and engagement rows. Itineraries still use the original route.

Assignment 012B2 corrects the default policy. PresentationGroup.Compatible checks explicit boundaries first. Equal categories then consolidate automatically, including categories introduced later. Different categories stay separate except for compatible construction and carrier legs. HasBoundary is shared with the earlier block pass so it cannot swallow a workshop change, distinct engineering session, gathering site, service kind or individual milestone. Historical runs may still split more finely for route, engagement or vessel attribution. Routine survey significance uses the presentation policy for its neighbors. The renderer reads one ordered grouping for prose and details, folding same-site material rows only in the temporary overview.

Snapshot 13 requires protected Full Rebuild through version 12. Existing entries already contain headings, mission numbers and module labels that cannot be corrected from the totals. Finalized HTML lacks regroupable detail, and the previous working day lacks sufficient module model and workshop evidence. Current working activities retain only the additional presentation evidence required. No group list or raw journal archive is persisted. See [Assignment 012B](Assignment012B.md).

## Assignment 012C

The interpreter records income units, bonuses and voucher allocations alongside the original amount. It consumes the existing commodity and vessel purchase hints at personal depot transfers. Only a matching delivery can nominate a source for mission presentation. ActivityBlock classifies the original actions and resolves same-day support after incidental material removal. A candidate separated from its destination by independent work reverts to its own classification. This leaves the 012B2 compatibility decision in PresentationGroup and keeps purchase measures independent of contract measures.

Snapshot 14 requires protected Full Rebuild through version 13. Finalized HTML cannot be regrouped from totals, and earlier working activities lack structured income details and depot associations. See the [classification and boundary inventory](Assignment012C.md).

## Assignment 012C2

Personal depot transfers consume existing same-vessel commodity hints. The interpreter retains candidate purchases for eligible deliveries, leaving quantity comparison to contextual association. ActivityBlock checks the surrounding delivery sequence after daily pickup extraction. A single matching load, combined load or repeated delivery work on that vessel can support inclusion. Each purchase keeps its original source and measure. Independent work interrupts the association.

PresentationGroup checks compatibility across intervening administrative payments and rank observations. It keeps the ordered timeline alongside the operation parts. The overview uses primary parts so an embedded fine cannot enter the mission totals or change the heading type. Prose and details use the same group. Details restore observations in source order with their times and service anchors. Historical totals still use the original day.

Snapshot 15 requires a protected rebuild through version 14. Finalized entries contain older rendered headings, and earlier snapshots discarded non-exact depot candidates. See [operational continuity](Assignment012C2.md).
