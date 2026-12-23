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

## Assignment 007 — M1A and M1B

These decisions supersede earlier M1 assumptions.

- Maintain independent careers per FID. Names are display labels. Initialize on first evidence and each unseen NewCommander, merging matching initial identification. Never claim the first observation is the career start. Allocate filesystem-safe, case-preserving directories with hyphens for spaces and suffixes starting at _2.
- Apply M0 eligibility and ordering. Skip committed filenames before opening any source, even for tail checks. Commit a whole batch across careers. Preserve history when files disappear. Only explicit rebuilds replace history from available sources.
- Group by local gameplay start date. Keep the date through midnight, menu returns and multipart rollover. Continue on the same date or when at most one hour separates a new execution from the previous applicable valid event, regardless of termination. Keep UTC times. Omit empty days.
- Combine finalized results with a provisional latest day for display. Finalize once when gameplay advances. Retain finished entries and details, breadcrumbs, vessel profiles and cumulative results. Keep temporary activities only for the working day.
- Record ordered visits including repeats, distinguish snapshots and carrier travel from FSD jumps, and sum only recorded FSD distances. Count visits and distinct systems separately. Attribute jumps and distance to identifiable vessels within a career. Keep last known vessel names, types and location.
- Produce one offline HTML chronicle per career with recorded statistics and vessel profiles collapsed, history open, newest days first and reversible day order. Include daily vessels, summaries, deterministic local prose and expandable source-ordered details. Escape journal content.

### Assignment 007A refinements

Keep individual identity independent of mutable names and localized models. Separate profile observations, occupancy, deployed vehicles, parent ships, planetary proximity and surface context. Auxiliary vehicles show their role without FSD statistics. Preserve uncertainty when control is unknown.

Capture origins before confirmed travel. The collapsed itinerary lists only interstellar passages in physical order, showing dated UTC times to seconds, known endpoints and either recorded distance or carrier passage. Display distances to two decimals without rounding stored values. Keep diagnostic references and internal identifiers out of ordinary presentation.

## M2 — Explicit Campaigns

[Assignment 012](Assignment012.md) adds independent, concurrent Campaigns scoped to a single career. Require an explicit initial system claim for construction. Keep collective progress separate from personal deliveries. A Community Goal requires positive cumulative personal contribution or reward evidence. Preserve enrollment and separate withdrawals and re-enrollments by CGID. Never sum snapshots, infer units, use inactivity as abandonment or equate completion with collective success.

Show nonempty ongoing and concluded groups above the daily chronicle with links in both directions, including earlier enrollment after qualification. Keep daily resource categories directly readable, group procurement quantities and recorded expenditure by supplier without transaction counts and order system findings consistently. Preserve all underlying measures and require explicit reconstruction of older histories.

### Assignment 012A

Keep uninterrupted primary work together across routine surveying. Retain significant exploration, independent commerce and chronological activity boundaries. Combine associated carrier market legs in either direction and distinguish recorded carrier sale proceeds in daily summaries. Preserve financial, vessel and exploration measures. Combine compatible construction and carrier runs, preserving significant boundaries. Present incidental encoded pickups once per day by category and material, keeping deliberate gathering separate. Apply aliases to reliably identified structured mission destinations. Retain explicit final top-group standings and require completion and positive contribution in the same period when preserving qualification after withdrawal.

Show qualifying goals as Active or Concluded at the latest career evidence. Respect withdrawal, renewed participation, explicit completion and reward evidence. Prefer explicit top-group standings. A balance snapshot cannot establish a reward.

Support optional user-maintained Aliases.json in the output folder. Update finalized and working presentations on ordinary updates, preserve journal identities and protect working output from invalid definitions. See the [guide](AlphaGuide.txt) for lookup rules and recovery.

### Assignment 012B

One chronological grouping decision per career day must drive narrative and expandable activity details. Under 012B2, an explicit domain boundary takes precedence. Otherwise adjacent activities in the same category consolidate by default. Different categories require explicit compatibility. Incidental surveying must use the same policy. Aggregate same-site gathering by category and material. Keep mission IDs and module model codes internal. Preserve compatible sequences across routine context changes. Retain original activities, attribution, individual engagements, mission evidence and historical links. Break groups at substantive incompatible work, individual milestones and domain-specific boundaries. A common outfitting location can include multiple vessels. Require matching model evidence for repeated module rows. Keep engineering sessions, deliberate gathering and substantive exploration visible. Never use a universal time cutoff, friendly name or day-wide category grouping to infer continuity. See [presentation policy and verification](Assignment012B.md).

### Assignment 012C

Reserve individual headings for explicit historical milestones. Give ordinary and unfamiliar actions the default consolidation policy. Combine consecutive sales of the same data type and consecutive redemptions of the same voucher type. Retain distinct locations, factions, financial terms and count units. Report bonuses within earnings and avoid claims of unique discovery counts.

Include reasonably supported purchases within the observed mission operation. Distinguish inferred supply from recorded purchases, deliveries and outcomes. Preserve cost, quantity, supplier, vessel, contract references and cumulative statistics. Leave ambiguous purchases independent and preserve substantive interruptions. See [acceptance cases](Assignment012C.md).

### Assignment 012C2

Evaluate supporting transactions in the surrounding operation. Mixed purchases, split deliveries, concurrent contracts and carried stock can produce unequal individual quantities. Require observed commodity and vessel evidence and preserve independent commerce. Show possible supply without asserting a contract allocation or cargo provenance.

Keep historical recognition separate from interruption. Preserve individual promotions, rank observations and routine liability payments in chronological detail when compatible activity resumes. Otherwise retain standalone presentation. Preserve timestamps, references, financial measures, vessel attribution and contract outcomes. Death, vessel destruction and substantive incompatible work remain boundaries. See the [seven-day acceptance review](Assignment012C2.md).
