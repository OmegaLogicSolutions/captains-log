# Assignment 011 — Activity coverage and closed alpha

## Compatibility and recovery

Desktop and CLI v0.5.0-alpha use the same processor. Snapshot **7** is required. A version 6 ledger records journals already processed without these activities. Even readable JSON lacks the evidence needed to populate finalized days. Incremental update refuses incompatible versions without modifying the history. Keep the earlier app and output and verify source availability before confirming Full Rebuild (CLI `--rebuild`). Only available eligible files can be recovered. A new empty output folder is another way to keep the previous history intact.

The normal rebuild path creates a uniquely named backup of the existing history under `backups/` before replacing it atomically. Backup failure prevents replacement. See the [alpha guide](AlphaGuide.txt) for recovery. No automatic migration, new dependencies or change to eligibility, filename ledger, career boundaries or local gameplay dates. Working days retain interpreted activities and compact supporting totals. Finalized days keep their HTML, with aggregate measures, source references and mission identity retained separately. No raw journal archive.

## Coverage assessment

Review used the Demo, [station services](https://elite-journal.readthedocs.io/en/latest/Station%20Services.html), [trade](https://elite-journal.readthedocs.io/en/latest/Trade.html), [other events](https://elite-journal.readthedocs.io/en/latest/Other%20Events.html) and [Odyssey](https://elite-journal.readthedocs.io/en/latest/New%20in%20Odyssey.html). Published examples do not cover every current event variant.

| Area | Interpretation and boundaries |
| --- | --- |
| Existing economics and fleet | Market purchases, sales, carrier logistics, construction contributions and supply evidence, community rewards, ship service, module transactions and engineering remain independent. A mission objective supplies no market transaction. Passenger manifests and cargo snapshots cannot prove a transport job succeeded. |
| Existing combat and travel | Retain conflict-zone participation, bonds, bounty awards and redemption, losses, rebuys, rank changes, travel, survey and cartography records, landings, biological analysis and sales. Combat mission counts are separate from kills. |
| Missions | MissionAccepted, MissionRedirected, MissionCompleted, MissionFailed, MissionAbandoned, Missions and personal CargoDepot collections and deliveries. Count the event Count once, excluding cumulative fields and WingUpdate. No speculative chains, destination arrival credit or invented start dates. |
| Mining | ProspectedAsteroid describes a prospect including the mineral list, motherlode and content when identified. MiningRefined provides production. LaunchDrone, fragments, CollectCargo and Cargo provide no tonnage credit. No extraction method or unique rock count inferred. |
| Materials | MaterialCollected and CollectItems record gathering. MaterialTrade records paid and received quantities separately. BuyMicroResources, MaterialDiscarded, EngineerCraft ingredients, EngineerContribution materials, Synthesis and TechnologyBroker materials have separate flows. Materials, backpack and locker snapshots, transfers and discovery notifications add nothing. |
| Other new activity | SearchAndRescue turn-ins with recorded rewards, PayFines and PayBounties payments, broker and engineer transactions, PowerplayJoin, PowerplayDeliver and positive PowerplayMerits gains. PowerplayCollect supplies context only. No merit balance or rank inferred from gains. |
| Deferred | Settlement visits, passenger manifests, generic salvage pickup, suit and weapon inventory changes, microresource barter and sales, individual crimes, unconfirmed claims, scans without an established accomplishment and ambiguous faction effects need stronger evidence or dedicated design. Routine controls, targeting, chat and status updates stay outside the account. |

The [Frontier development log](https://www.elitedangerous.com/news/elite-dangerous-october-dev-log-2026-law-disorder) and [Law & Disorder release announcement](https://store.steampowered.com/news/app/359320/view/676265139769446348) describe changes to crime and enforcement. The observed payment events establish only amounts paid. CommitCrime and older bounty fields cannot establish a current crime tier, confirmation, liability, jurisdiction-wide clearance or detention history. Current event examples for those transitions are still needed. Campaigns, expeditions, wars, strategic BGS and Powerplay grouping are outside this assignment.

## Evidence and presentation

- Positive MissionID within one career joins events over files, days, application restarts and vessel changes. Repeated acceptances and all events after the first terminal lifecycle event are ignored for lifecycle purposes. Active means ever listed in Active. Missing rows and list-only Complete or Failed fields do not resolve missions. Unresolved counts cover accepted or listed-active identities without an explicit terminal event. They do not describe a current mission board.
- Prefer localized objectives, issuer and recorded destination, retaining new instructions at the redirect. Template families supply categories such as transport, sourcing, passenger, combat, assassination, courier, mining, recovery, research, on-foot and evacuation. Unknown families remain Other. Each stage records only its own available ship context. Vessel measures include supported depot work and mining. Rewards belong to the Commander. Reward, MaterialsReward and CommodityReward are distinct from trade proceeds and gathering. Missing amounts stay unknown.
- One MiningRefined represents one tonne. Production and prospecting are grouped by recorded site and ship. A refinery location may differ from the rock's origin. A market sale qualifies as a subset of gross sales only after an empty ship hold, continuous same-ship evidence and sufficient unsold matching production. Contradictory cargo, purchases, pickups, transfers, possible mission cargo, uncertain sales, session boundaries and vessel changes invalidate the link. This intentionally misses some legitimate sales. No estimate of profit.
- Raw, manufactured, encoded and Odyssey resources are separated when labeled. Unclassified spending stays unclassified. Inventory observations and repeated mission outcomes never increase acquisition. Independent collection events are not deduplicated by matching names or timestamps. No current stock calculation.
- Consecutive related actions share a narrative and expandable breakdown. Stage rows link to earlier acceptance when known. Pickups following combat, exploration or mining with matching travel and vessel context appear in supporting details. This proximity rule cannot prove the activity caused the pickup. Engineering ingredients, discards, purchases and merits use daily supporting totals. Collapsed summaries link measures and mining locations to the first available example. Aggregate-only supporting rows have no invented timestamp.
- Module moves recognize empty slots on either side, suppress two empty slots and preserve occupied swaps. Localized names can include size from the item code. Internal class codes do not establish a letter rating. The exploration body group has a nested rule and distinct heading color within the existing indentation.

## Reconciliation against Assignment 010

A local comparison used the saved version 6 snapshot and exactly the same 128 eligible Demo files in two careers. The filename ledger, fleet, finalized day counts (96 and zero), all 25 previously recorded action categories including quantities and credits, individual vessel measures across ten vessels, service records excluding descriptive wording, construction projects and material lines, discoveries and full exploration state matched. Travel remained 2,594 hyperspace jumps, 74,182.846 LY and 2,638 visits. No old statistical changes were found. HTML changes cover added activities, chronology, links, slot wording and hierarchy.

| Additional observed measure | Demo result |
| --- | --- |
| Accepted / completed / failed / abandoned | 363 / 293 / 59 / 10 |
| Listed active / accepted or listed without an observed outcome | 108 / 6 |
| Redirects / personal depot loads / deliveries | 62 / 21 / 78 |
| Explicit completion credits | 699,012,486 across 271 completions, 22 without a recorded amount |
| Mission material units | 188 |
| Prospecting events / refined tonnes | 593 / 1,368 |
| Provenance-linked sales | None met the conservative test |
| Gathered including Odyssey | 5,692 units including 10 CollectItems units |
| Material trades | 54, with 382 paid and 507 received |
| Engineering / synthesis / broker / engineer contribution material units | 1,084 / 65 / 67 / 100 |
| Search and rescue | 23 turn-ins, 69 items, 1,553,203 cr |
| Fine / bounty payments | 8 / 13, totaling 2,850 / 19,375 cr respectively |
| Powerplay | One pledge, five deliveries, 40,758 recorded merit gains in units |

Four repeated failure events did not increase the failure count. Four of 66 redirects followed a recorded failure and did not reopen a mission. Wing updates were excluded. Counts are journal observations, not official totals. The old snapshot was 5,402,796 bytes. The new one was 7,103,220 bytes including additional rendered history and interpreted state. One CLI rebuild took 2.90 seconds with sampled peak working set around 80 MiB. The first rebuild backup matched the saved version 6 bytes by SHA-256.

## Validation and release

- Windows x64 build 26300, .NET SDK 10.0.405. Solution format verification and Release build passed with zero build warnings or errors. All 100 tests passed, including 12 new cases in OperationsTests.cs. Git whitespace checks passed.
- Synthetic tests covered same-day and cross-day stages, repeated lists, absent acceptance, duplicated rewards, reused IDs across careers, redirects, ship changes, partial records, settlement, passenger, rescue and research classification, inventory conflicts, traceable and unlinked sales, resource flows, module moves, navigation, replay and version 6 preservation and backup. A positive mining sale link was demonstrated synthetically only.
- Cumulative 32/64/96/128-file processing with serialized reloads matched full rebuild bytes and both reports. A transient DLL lock during the comparison build cleared on retry. A separate repeat confirmed the matches and verified fleet, service and exploration data.
- Ran `scripts/Publish.ps1 -Offline`. Extracted the unsigned self-contained archive outside the checkout with isolated preferences. Automated Windows Forms checks covered initial processing, restart, unchanged update, two choices, selecting and invoking Open Chronicle, confirmed rebuild with backup, unavailable journal folder, 96-to-128 update, cancellation and persisted output selection. SHA-256 matched for all three outputs (history and both reports) across CLI, desktop rebuild and desktop incremental update.
- All 4,601 internal links resolved in the acceptance reports with unique IDs per file. Headless Chrome and Edge each opened 41/41 synthetic links through collapsed details and loaded both embedded images. Edge emitted a pipe access diagnostic but returned the expected results. Browser tests used synthetic data. No independent clean-machine install, interactive default-browser inspection or comprehensive live-game validation was performed.
- `dist/CaptainLog-v0.5.0-alpha-win-x64.zip` is 46,316,143 bytes. SHA-256 is `491BB021C22C77FA6DC4579155E48DE1C86C3C2449698EECB7DAAFA5A4B18918`. Contents verified as CaptainLog.exe, README.txt, two runtime licenses and one notices file. No private data, development artifacts or external publication. Acceptance HTML is under `output/latest/careers/<career>/chronicle.html`. The previous ZIP remains available.

No scope deviations identified. Further work should use verified current crime events and additional cargo provenance examples before broadening attribution. Campaign recognition remains deferred.
