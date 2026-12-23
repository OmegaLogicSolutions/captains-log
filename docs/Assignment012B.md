# Assignment 012B and 012B2 — Generalized chronicle presentation grouping

Captain's Log v0.6.1-alpha. Git baseline c546934 on main. The 012B2 comparison uses the saved 012B candidate, which was still uncommitted. All processing used synthetic fixtures and the authorized Demo collection.

## Decisions and limits

A location or vessel change can matter to a historian without ending the activity a reader is following. The previous mission renderer exposed every route break, while the combat renderer grouped adjacent blocks independently of prose. PresentationGroup now walks the ordered blocks of one career day once and tests each against its immediate predecessor. Closing a group is permanent for that day. The renderer receives the ordered parts plus one overview for the period and narrative. Combining summaries creates only temporary display data. No interpreter records are removed or credited again. Day, career, vessel and Campaign measures still derive from the original evidence.

Keeping each block as a part preserves engagement identity and vessel attribution. Flattening everything into a single activity would lose this context. Separate scans in each renderer could disagree about boundaries. A configurable engine would add policy storage and validation without an identified user requirement. The original 012B whitelist required new categories to opt in. Assignment 012B2 removes that default. PresentationGroup.Compatible rejects explicit boundaries first, accepts equal categories automatically, then permits only explicitly compatible different categories. There is no elapsed-time rule. DefaultGroupingTests exercises a previously undefined category value, real mining blocks, unrelated categories and explicit exceptions.

- Missions can cross stations, systems, journals and vessels. The summary uses observed operations and rewards. Timed details show locations, objectives, issuers, cargo, acceptance links and rewards. MissionIDs remain in the mission dictionary and interpreted evidence only. Redirects remain subordinate. A common heading implies no relationship between contracts.
- Combat parts retain their original engagement, time, intensity, factions, location, vessel and awards. Non-zone combat remains identifiable. Contiguous construction and carrier legs can share a heading across vessels. Independent commerce stays separate. No ownership or cargo provenance is inferred.
- Compatible exploration parts share an overview. Original findings and route itinerary remain available. Routine survey and short shipboard pickup handling precedes grouping. The existing encoded pickup rule also applies next to mission work. It still excludes identified signal sources, combat zones and on-foot pickups. Daily and dedicated material rows have disjoint inputs. Individual source anchors preserve links when collected rows move.
- Outfitting requires the same observed market or a matching place and system when both market IDs are missing. Known system changes split visits. Unlocated same-vessel rows can remain together at the same route position. Unknown locations cannot join different vessels. The displayed alias never establishes equality. Each vessel retains its own ordered rows. Only adjacent simple purchases, stores or retrievals with matching operation, model evidence, description and price can collapse. Each source keeps its own link target. Exact model codes stay internal. The report shows localized names, readable size and explicit ratings where available. An unavailable readable name can appear as “module”. Two variants may have identical readable labels but remain separate operations. No class code is converted to a rating. Missing or compound model evidence limits consolidation.
- Changes of engineering session, vessel, engineer or established site separate work to preserve distinct visits and modifications. Gathering changes at different known sites or signal-source contexts. A route change alone leaves same-site gathering together. Material quantities come from one combined overview, with original source anchors and vessel labels. Services split by WorkKind so fines, trades and other service actions cannot inherit each other's label. Milestones always remain individual because each is a chronological accomplishment. A single procurement purchase retains its concise inline treatment and can separate mission runs even when it has no expandable heading.

ActivityBlock can retain narrower historical boundaries without using them to classify the surrounding undertaking. During survey classification, only routine scans with vessel context matching a neighbor can be incidental. The neighbors must pass PresentationGroup.Compatible. This permits threshold-length surveying across mission route changes. Noteworthy findings still force exploration, and standalone sustained surveying retains its threshold. A long routine detour between compatible operations remains ambiguous.

Snapshot 13 requires a confirmed Full Rebuild for versions through 12, including earlier builds with the same product version. Earlier finalized HTML already contains the old groupings and identifier text. The protected backup mechanism remains unchanged. Keep the previous application and output for recovery. Subsequent alias edits still work through Update Chronicle. No migration, permanent group archive or new dependency was added.

## Assignment 012B2 acceptance comparison

The larger Demo career changed from 1,173 to 1,145 expandable chronological headings. Combat stayed at 90, independent carrier logistics at 17 and combined hauling at 19. Daily Materials Gathered remained on 43 days. Mining changed from 10 to 8, gathering from 94 to 85, missions from 225 to 215 and exploration from 150 to 138. Engineering increased from 44 to 56 as distinct engineers and workshops were kept separate. Historical totals remained identical.

| July gameplay day | 012B → 012B2 headings | Mission headings | Outfitting headings |
| --- | ---: | ---: | ---: |
| 17 | 5 → 5 | 1 → 1 | 0 → 0 |
| 26 | 24 → 25 | 9 → 9 | 4 → 4 |
| 27 | 28 → 28 | 5 → 5 | 7 → 7 |
| 28 | 21 → 21 | 3 → 3 | 3 → 3 |

July 17 quantities, purchases, proceeds and material rows matched the previous report. July 26 now separates Felicity Farseer's FSD work at 06:34 from The Dweller's distributor work at 06:35 UTC the next morning. July 27 keeps both ships under the same workshop, with three size 5 retrievals together and the size 6 rack separate. July 28 retains the courier run. The larger report no longer shows the 886 raw mission number labels. Checks also found no raw module identifiers or internal class code labels in the updated Demo outfit rows.

### August 1 Guardian site

The Shroud at Synuefe PX-J c25-8 7 a now has one Material gathering section from 03:16 to 04:40 UTC. The previous four sections were 03:16–03:42, 03:46–04:10, 04:13 and 04:16–04:40. Independent sums of Demo MaterialCollected records for these minutes matched the report.

| Category | Journal quantities | Total |
| --- | --- | ---: |
| Manufactured | Guardian Power Cell 78, Guardian Power Conduit 90, Guardian Sentinel Weapon Parts 39, Guardian Technology Component 27, Guardian Wreckage Components 69 | 303 |
| Encoded | Guardian Module Blueprint Fragment 3, Pattern Alpha 6, Beta 3, Delta 6, Epsilon 3 and Gamma 3 Obelisk Data | 24 |

No site, vessel, date or gathering-specific permission is needed to join these blocks. The site rule can only stop a join. All contributions remain in the original day evidence.

## Earlier 012A to 012B comparisons

Counts are expandable chronological activity headings on the local gameplay day. The itinerary, daily materials, Campaign links and inline single purchases are excluded. All times below are UTC.

| July day | All before | All after | Missions before → after | Outfitting before → after | Gathering before → after |
| --- | ---: | ---: | ---: | ---: | ---: |
| 17 | 5 | 5 | 1 → 1 | 0 → 0 | 0 → 0 |
| 26 | 45 | 24 | 27 → 9 | 4 → 4 | 3 → 0 |
| 27 | 44 | 28 | 17 → 5 | 8 → 7 | 4 → 1 |
| 28 | 26 | 21 | 9 → 3 | 2 → 3 | 2 → 2 |

July 17 retained Missions, Construction, Engineering, Exploration and Construction and Fleet Carrier Logistics in that order. The final group still spans 01:35–08:19 on July 18. Per-commodity and material comparisons matched 012A. The 22 deliveries totaled 27,104 t. Purchases totaled 48,937 t for 216,520,949 cr. Carrier sales yielded 94,118,640 cr for 12,320 t and other market sales yielded 153,675,022 cr for 9,513 t. The daily section retained 33 encoded units across five materials.

July 26 includes uninterrupted mission runs at 00:34–00:52, 03:50–04:53 and 04:59–06:24 on July 27. Outfitting between the latter runs remains separate. July 27 has shared workshops at 01:03–01:04 and 03:11–03:14 on July 28. The second retains the Shroud and the Reliant separately, including three consecutive matching size 5 rack retrievals. A different workshop previously combined with unrelated work now splits the earlier 02:26–03:09 section.

July 28 combines seven mission headings into the 20:38–22:52 group, covering the continuous courier sequence from 22:24. Four acceptances and seven completions are recorded in the wider group. The 06:06 and 06:19 outfitting visits on July 29 are at different markets in different systems, accounting for the extra heading.

## Files

Added this report, PresentationGroup.cs, PresentationGroupTests.cs and DefaultGroupingTests.cs. Updated README, AlphaGuide, Architecture, Requirements, Activities, ActivityBlock, ActivityInterpreter, ActivityNarrative, ActivityReport, EngineeringInterpreter, OperationsReport, Processor, Report, ChronicleRefinementTests and OperationsTests.

## Final 012B2 verification

- Windows x64, .NET SDK 10.0.405, Release solution build with zero warnings and errors. All 142 tests passed. Solution formatting verification and Git whitespace checks passed.
- The synthetic 15-activity sequence yielded Combat, Carrier, Combat, combined hauling, Exploration, Combat, combined hauling, Combat, Exploration. All six engagement identities remained distinct. Tests also compare ordered evidence and serialized day totals before and after presentation, check multi-vessel and location boundaries, career/day isolation, links, aliases, mission continuity across journals and interruption by engineering.
- The protected CLI rebuild of 128 eligible Demo journals and two careers took 3.62 seconds including launch, with 91.91 MiB peak working set sampled at 20 ms intervals. Snapshot size was 7,642,663 bytes. The first rebuild backup matched the saved 012B snapshot by SHA-256. An idle update processed zero journals and left history unchanged.
- Serialized reloads at 32, 64, 96 and 128 journals yielded byte-identical history and HTML to full reconstruction. Compared with the saved 012B baseline, complete totals including the open day, 25 action categories, 11 vessel activity records, fleet, exploration, mission outcomes, ledger and finalized day counts matched. Combined travel stayed at 2,594 jumps, 74,182.846 LY and 2,638 visits. No statistical corrections were required.
- Applied aliases to the incrementally reconstructed history and compared against a separate full reconstruction with the same file. Both reports and state matched byte for byte. An idle alias edit updated the July 27 workshop and escaped the system label without changing history. The acceptance output retains the original journal labels.
- Both reports had unique IDs, balanced disclosures, no residual alias slots and all 3,779 internal links resolved. All 5,580 prior event targets in the larger report were retained, including former encoded collection targets. Chrome and Edge each opened 43/43 synthetic links from collapsed disclosures and loaded both images.
- Ran scripts/Publish.ps1 -Offline with process-scoped RemoteSigned. Verified the extracted v0.6.1-alpha executable, README, two licenses and runtime notices outside the repository with isolated settings. Verified version 12 refusal without modification, initial processing, restart, idle update, two career choices, alternate selection, confirmed rebuild and backup, unavailable journal folder, 96-to-128 update, cancellation and persisted output choice. Both desktop runs matched CLI state and reports by SHA-256. This unsigned candidate has not been tested on a clean machine or published externally.

Private checks are under `output/validation/012B2/` for this correction. No Linux packaging or intrinsic Campaign implementation was undertaken.

## Local deliverables

- `C:\Dev\captains-log\dist\CaptainLog-v0.6.1-alpha-win-x64.zip` (46,340,984 bytes)
- SHA-256 `3136C0A07B6B1260F78B3BC3417EBB3DA28AA521ADFE149200265272B785610D`
- `C:\Dev\captains-log\output\latest\careers\CHROME-FARAOH\chronicle.html`
- `C:\Dev\captains-log\output\latest\careers\EXOR-ZERO\chronicle.html`
