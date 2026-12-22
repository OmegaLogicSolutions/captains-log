# Assignment 012A — v0.6.1-alpha candidate

## Final acceptance corrections

Product version remains v0.6.1-alpha. The previous candidate used snapshot 10. Snapshot 11 requires a protected Full Rebuild because finalized entries cannot reclassify old pickups and hauling legs, separate mission destination fields or recover final top-group observations. An ordinary update refuses incompatible histories. The first rebuild backup matched the previous candidate by SHA-256. The alias file remains independent.

The renderer moves a run of up to three encoded collection events to one daily Materials Gathered section when it borders freight, procurement or commerce on the same known vessel. Routine surveying and other short eligible pickups can intervene. On-foot, combat-zone and identified signal-source collections are excluded. Signal context uses USSDrop or a USS destination drop until travel or location resets it. Planetary raw runs retain their existing presentation. The daily section uses the original category and material aggregation, retains observed places and provides the historical link target. The chronological blocks omit these pickups. Missing signal evidence and brief intentional scans near trade remain ambiguous.

Adjacent compatible construction and carrier runs share a heading and separate project, carrier and procurement detail. Vessel, operating mode, engineering, combat, missions, significant exploration and independent commerce still bound a run. Purchases at a carrier alone do not establish a delivery. The same evidence supports the independent financial and construction totals.

Structured mission destinations preserve system, station and settlement labels separately. System lookup uses the destination address or the existing career and exact-name rules. A station requires a destination-specific MarketID. The current dock's MarketID cannot identify a remote destination. Mission prose and settlement text remain literal. Redirects use the corresponding new destination fields.

Each goal period retains its own completion flag and explicit final top group alongside latest and best observations. An incomplete observation cannot clear a final group. Earlier withdrawn contributions cannot qualify an empty re-enrollment through its completion. Confirmed participation with completion in the same period and explicit reward evidence still survive discard. Re-enrollment and final top-group changes were tested synthetically.

### July 17 gameplay day

Before correction there were 24 blocks, including eight Material gathering, eight Construction and five Fleet Carrier Logistics blocks. The corrected report has five chronological blocks. Times are UTC and span midnight.

| Activity | Start | End |
| --- | --- | --- |
| Missions | Jul 17 16:42 | Jul 17 16:42 |
| Construction | Jul 17 16:53 | Jul 18 00:24 |
| Engineering | Jul 18 00:35 | Jul 18 00:36 |
| Exploration | Jul 18 00:54 | Jul 18 01:32 |
| Construction and Fleet Carrier Logistics | Jul 18 01:35 | Jul 18 08:19 |

Compared the previous and corrected HTML by aggregating project manifests, purchases by commodity, recorded cost, daily sale categories and encoded collection rows. All matched.

- 22 deliveries, 27,104 t to Twohy Gateway. Aluminium 18,480 t, Titanium 6,160 t and Ceramic Composites 2,464 t.
- 48,937 t purchased for 216,520,949 cr. Fleet carrier sales of 12,320 t yielded 94,118,640 cr. Other market sales of 9,513 t yielded 153,675,022 cr in gross proceeds.
- 33 encoded units in one section. Aberrant Shield Pattern Analysis 3, Anomalous Bulk Scan Data 9, Classified Scan Databanks 3, Distorted Shield Cycle Recordings 12 and Inconsistent Shield Soak Analysis 6.

## Activity presentation

The existing daily threshold for routine surveying remains three full system surveys or ten detailed scans in a run. A run of honks, completions and detailed scans between compatible primary runs on the same vessel is incidental even above that threshold. Compatibility uses the existing activity, vessel, session and location rules. Mapping, discovery, noteworthy bodies, footfall, biological analysis and system accomplishments remain visible. Notable destination milestones still break a run. A prolonged detour between compatible jobs may be understated. Unmatched purchases and changes of activity can still separate jobs. Day and vessel measures are calculated before presentation.

A recorded carrier sale or a sale with same-vessel, same-commodity purchase evidence at a carrier selects Fleet Carrier Logistics. Same-day associated purchases follow their destination block. Explicit construction deliveries retain precedence. Other carrier buys can stand alone. Purchases are consumed as hints once, subject to existing cargo resets. Adjacent compatible legs can span commodities, suppliers and destinations. Intervening combat, significant exploration and independent trade remain separate. Arrows show recorded purchase and sale sites. They cannot prove provenance, ownership, profit or construction intent. Missing carrier type limits recognition. Daily sales distinguish confirmed fleet carriers from other markets, which can include unclassified sites. Missing values remain partial.

## Community Goals

A positive personal observation in the current participation period qualifies the goal. Withdrawal hides it until another qualifying enrollment, with exceptions for prior confirmed completion with participation or explicit reward. A CGID retains all periods. Discard cannot erase those historical facts. Activity totals remain independent. Expiry compares against the latest dated career evidence shown in UTC. A scheduled conclusion makes no outcome claim. Explicit completion, recorded reward and tier remain separate. The optional boolean IsSuccessful on a completed observation is covered synthetically. No such field is assumed to exist. PlayerInTopRank with positive TopRankSize identifies the group. Best observed group survives later observations.

The product owner confirmed the Lady Zi goals ended November 19 with positive contributions. The November 19 21:02 session first showed a balance of 300 Mercenary Coins in a recurring Statistics bank account snapshot. No corresponding reward event was found. A balance or its change cannot identify a goal reward. This observation came from the owner. Development used Demo and synthetic journals only.

## Construction evidence and deferred work

The owner observed Twohy Gateway construction MarketID 3967595778 and a separate finished station MarketID 4379015427 for Adkins Beacon / Alice Smallcat Beacon. The finished ID persisted from offline through operational observations. No explicit linking event was identified. A friendly name can label each independently. Neither orbital nor planetary investigation established an explicit commissioning event for subsequent projects. Planetary approach and departure preceded later depot observations. Only initial colonisation claims establish Commander initiation. Docking, station type, faction and system ownership do not.

For Assignment 013 consideration, Orbital Construction Site: Denning's Pride, SpaceConstructionDepot in Col 285 Sector PZ-C b27-6, SystemAddress 13866704446977, MarketID 3953201666, illustrates repeated contributions to someone else's project. Future intrinsic qualification should distinguish sustained from incidental deliveries, include earlier contributions retrospectively, show first and last personal dates and multiple vessels, and preserve independent completion observations. Qualification thresholds remain open. No intrinsic recognition was implemented.

## Persistence and operation

See [architecture](Architecture.md) and [user guide](AlphaGuide.txt). Snapshot 11 requires one authorized Full Rebuild from complete journals for earlier histories. Keep the previous application and backup for recovery. Frozen version 9 and earlier entries lack entity slots and evidence for regrouping. The independent reference avoids re-ingestion for every subsequent label change. Unknown IDs retain original labels. Free text, body names and market names without IDs are not renamed by similarity. Duplicate keys fail validation even when their labels agree. Identical friendly names on different entities are allowed.

## Verification

Windows x64, Release, .NET SDK 10.0.405. Zero build warnings or errors, 130 tests passed. Formatting verification passed. Tests cover bracketed and independent surveys, mapping, directional carrier operations and combat boundaries, sale splits, goal evidence and participation, compatibility, escaped aliases, invalid inputs, idle addition, edits, removal, backup and restored history.

CLI rebuilt 128 eligible Demo files and two careers in 3.67 seconds including startup. Peak sampled working set was 88.04 MiB at 20 ms intervals. History measured 7,515,607 bytes. The initial backup matched the saved version 10 history by SHA-256. Idle processing reported zero new journals. Serialized reloads after 32, 64, 96 and 128 files matched full history and both HTML reports byte for byte.

Compared with the initial Assignment 012A candidate, complete serialized totals including working days matched for both careers, including 25 action categories and 11 vessel activity records. Fleet, exploration, processed ledger, finalized day counts and mission outcomes matched. Combined travel remained 2,594 jumps, 74,182.846 LY and 2,638 visits. No statistical adjustment was required.

Both reports had unique IDs, balanced disclosures and all 3,983 internal links resolved. Chrome and Edge each opened 43 of 43 synthetic links from collapsed sections and loaded both embedded images.

The 96-to-128 incremental Demo history with a separate alias file matched an alias-enabled full reconstruction byte for byte. Editing a label with zero new journals changed the intended report. History stayed identical to the unaliased run. The affected report changed and the other career remained identical. Validation files are private under `output/validation/012AF/`. Acceptance reports under `output/latest/careers/` retain the original journal labels.

## Windows package

Built locally with scripts/Publish.ps1 -Offline using process-scoped RemoteSigned for the local scripts. The unsigned ZIP contains the versioned executable, README, two runtime licenses and runtime notices. Extracted outside the repository with isolated preferences. Verified older history refusal without modification, initial update, restart, idle update, two career choices, alternate selection, confirmed rebuild and backup, unavailable journal directory, 96-to-128 update, cancellation and output preference persistence. The desktop rebuild and incremental state and both reports matched CLI SHA-256. No clean-machine check or external release. Git whitespace and formatting checks passed.

- `C:\Dev\captains-log\dist\CaptainLog-v0.6.1-alpha-win-x64.zip` (46,336,311 bytes)
- SHA-256 `D9C8124A9D293D84D3FCB8AB174CCDA7F9B660F712C68B1DAB2C021E8E72922A`
- `C:\Dev\captains-log\output\latest\careers\CHROME-FARAOH\chronicle.html`
- `C:\Dev\captains-log\output\latest\careers\EXOR-ZERO\chronicle.html`

## Change inventory

Added this record, Chronicle/Aliases.cs Tests/PresentationTests.cs and Tests/AcceptanceTests.cs. Modified README, AlphaGuide, Architecture, Requirements and Roadmap. Updated the Chronicle and Desktop project versions. Chronicle changes cover Activities, ActivityBlock, ActivityInterpreter, ActivityNarrative, ActivityReport, CampaignInterpreter, CampaignReport, Campaigns, ExplorationReport, History, Interpreter, LocationContext, MissionInterpreter, Operations, OperationsInterpreter, OperationsReport, Processor, Report and TravelInterpreter. Updated CampaignTests, ChronicleRefinementTests, ConsolidationTests and OperationsTests. No new dependencies.
