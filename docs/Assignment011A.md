# Assignment 011A — Chronicle refinement and activity consolidation

## Implementation and source review

The daily aggregate still reads the full interpreted day. ActivityBlock separately selects the runs that belong in the narrative and detail sections. This keeps the existing Working Day, career and vessel totals independent of presentation.

- **Missions.** Redirects appear in collapsed Mission context with the original title, subsequent instructions when different, recorded destination and earlier acceptance link. They do not split consecutive acceptances or turn-ins. Outcomes link back to observed acceptances. Cumulative mission counts have no example links. A mission can have the same localized title before and after a change of destination.
- **Associations.** The 128 Demo files contained 104 CollectCargo records with positive MissionID and 128 CargoDepot updates. Known unresolved mission IDs support pickup, purchase, material and combat annotations. Only personal Collect and Deliver depot counts enter the existing transfer measures. WingUpdate and cumulative fields do not. Bounty and FactionKillBond examples supplied victim faction but no mission ID. A single accepted unresolved assassination with both exact pilot and faction matches can be shown as a target match. A faction, ship type, compatible activity or active mission alone is insufficient. No note creates a kill, reward, delivery, additional purchase or mission outcome.
- **A and B.** Gathering requires matching system, site, travel position, vessel, mode and engagement. Explicit collection sites or bodies take precedence over remembered location. Context-compatible pickups can support an engagement, mining operation or same-body exploration. Supporting items stay separate from primary Items. Last follows both, so a pickup can extend the displayed period without becoming an award. Combat uses one UTC range with vessel and system headings and per-engagement periods only when needed. Ambiguous or separate gathering remains independent.
- **C.** No Demo depot event followed a recorded outcome. Synthetic coverage verifies that a later personal transfer retains its quantity and is labeled after the outcome without borrowing active context, reopening the contract or paying twice. Four depot-only identities surfaced in comparison. They are retained without inventing acceptance or resolution.
- **D.** Routine survey starts, ordinary completions and detailed scans contribute to totals even when omitted from the narrative. Any discovery, noteworthy encounter, mapping, first footfall, analysis or system-wide achievement qualifies. For otherwise routine consecutive surveying, the presentation heuristic is three completed systems or ten detailed scans. Neither landing nor mapping is required. These thresholds are reviewable and do not change statistics. Starts alone have no prose. System-only discoveries and completed surveys have system headings when displayed. Body labels lose only a matching system prefix followed by a space. Compact inline findings keep noteworthy anchors, auxiliary support and full biological names.
- **E.** OriginalObjective retains acceptance wording and Objective tracks subsequent instructions. Day rows capture context as it was observed. The renderer does not look ahead to a later lifecycle state.
- **F.** AddFinding groups observation type, system and body in an Observation and supplies the vessel and optional description. This removes independent positional location and finding arguments from Add. The remaining domains share the existing activity creation path. Replacing every call with an unrestricted options object would obscure domain rules.
- **Procurement and names.** A standalone single purchase appears once in daily prose with known quantity, commodity, cost, supplier, vessel and UTC marker. Multi-purchase details retain totals and group commodities by supplier. Other freight distinctions and mining provenance are unchanged. Localized display names take priority, with initial capitalization on fallback names.

## Compatibility

Both applications use snapshot **8**. Older versions contain finalized HTML that cannot be regenerated from cumulative totals. Update rejects them before processing. A user must confirm Full Rebuild or explicitly use CLI `--rebuild`. Verify all journals are available first. Missing originals can leave gaps. Keep the prior application and output for recovery. The existing backup and atomic replacement path remains in effect. A fresh output folder can preserve the earlier history independently. Desktop incompatibility messaging directs the user to rebuild without suggesting disk or permission problems.

## Acceptance artifacts

- `C:\Dev\captains-log\output\latest\careers\CHROME-FARAOH\chronicle.html`
- `C:\Dev\captains-log\output\latest\careers\EXOR-ZERO\chronicle.html`
- `C:\Dev\captains-log\dist\CaptainLog-v0.5.1-alpha-win-x64.zip`

## Reconciliation and performance

Compared with a saved Assignment 011 version 7 snapshot of the same 128 eligible Demo files. The filename ledger, two careers, fleet, exploration state, finalized day counts (96 and zero), systems, visits, mileage, discoveries, construction aggregates, 25 action categories and vessel measures matched. Service comparison excluded display descriptions. Operation counts, quantities, credits, completion categories, locations and resource flows matched after normalizing capitalization. Mission acceptance, outcome, resolution and active-list evidence matched. There were no intentional statistical corrections.

- 363 acceptances, 293 completions, 59 failures, 10 abandonments, 699,012,486 cr and 188 mission material units. 62 redirects remain recorded. Depot measures retain 1,211 t collected and 14,144 t delivered.
- 593 prospecting observations, 1,368 t refined and 5,692 gathered units. Travel remains 2,594 jumps over 74,182.846 LY and 2,638 visits.
- Comparing finalized HTML only, exploration headings fell from 225 to 170 and mission headings from 417 to 359. The 58 standalone redirect sentences disappeared. Independent gathering sections rose from 192 to 207 with stricter site and context checks. Mining remained at ten blocks.
- One Release CLI rebuild took 2.75 seconds with a sampled peak working set of 82.3 MiB. History grew from 7,103,220 to 7,143,361 bytes, including new context fields and rendered details. The first automatic backup matched the version 7 snapshot by SHA-256.

## Verification

- Windows x64 build 26300, .NET SDK 10.0.405. Release solution build passed with zero warnings or errors. Formatting verification and Git whitespace checks passed. All 108 tests passed. Eight new cases cover routine scan and redirect consolidation, rewards and late transfers, depot-only identity, sustained surveying, collection sites, supporting timestamps, combat matching, procurement and version protection. Existing presentation assertions now check compact inline anchors, system headings, UTC combat and absence of incomplete-survey prose.
- A serialized reload at 32, 64, 96 and 128 journals reproduced the full CLI snapshot and both HTML files. The comparison was rerun successfully after PowerShell treated a progress message on stderr as an error.
- Ran `scripts/Publish.ps1 -Offline`. The unsigned ZIP is 46,319,452 bytes, SHA-256 `4D05534CFBB1B0D0C07A00BE8A27E57DDC5C71E2C2914839BB504E059E5D9DE6`. Verified the extracted executable version, README, two licenses and runtime notices. No other files were included.
- Automated the extracted Windows Forms app outside the checkout with isolated preferences. Version 7 produced a Full Rebuild warning without disk-space advice and remained byte-identical. An unavailable folder produced a separate access message. Initial update, restart, two career choices, Open Chronicle invocation, confirmed rebuild and backup, cancellation, 96-to-128 incremental update and output preference persistence passed. Desktop rebuild and incremental results both matched CLI SHA-256 for history and each HTML file.
- All 4,310 report links resolved with unique IDs in each document. Chrome and Edge each opened 39/39 synthetic links from collapsed sections and loaded both embedded images. Edge emitted a pipe access diagnostic while returning the expected results. No clean-machine test or interactive inspection of the default browser was performed.

## Limitations

Collection proximity and the sustained-survey threshold are presentation judgments. Missing or stale location context limits attribution. Target matching is supporting evidence only and cannot establish mission success. No additional domains, campaigns, dependencies or external publication. Changes remain uncommitted on main.
