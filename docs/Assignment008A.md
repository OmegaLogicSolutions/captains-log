# Assignment 008A — Activity consolidation and chronicle refinement

## Reading the chronicle

The daily heading uses the existing local gameplay date. Expanded blocks give UTC times to the minute. The original timestamps and journal order drive interpretation. The itinerary retains each interstellar jump. Routine travel, docking and refuelling can occur within a block. A different activity, vessel, walking context or engagement starts a new block. Milestones and redemptions stand alone. No elapsed-time threshold was added.

### Procurement and destinations

A purchase records the supplier, system, market, station type, vessel, commodity, quantity, known cost and source. Commodity matching ignores case, a leading dollar sign, a trailing semicolon and the localized name suffix. A subsequent contribution or sale consumes the outstanding hints for that commodity. Only matching vessel evidence supplies a relationship. In-system matches require no jump. Empty ship holds, transfers, ejections, shipyard changes and death discard hints.

- A contribution identifies construction. Changing supplier, project or commodity alone keeps a run together. The last observed project percentage can include other participants.
- A sale to a known FleetCarrier market identifies Fleet Carrier Logistics. The carrier can supply a later purchase independently. A carrier sale counts as one delivery per sale transaction. Several sales on one docking can therefore count separately.
- Other sales appear under Commerce. A missing carrier identification can hide a carrier destination. The latest market observation supplies missing station details. There is no external lookup or ownership inference.
- Unmatched purchases appear under Procurement. A finalized day keeps that classification. Only the most recent pending hint per commodity carries forward at rollover. A later destination can reference that supplier without charging the purchase again.

These links establish a sequence. A partial delivery can consume a hint, and mixed cargo or gaps can obscure the actual source. No matching of individual tonnes, profit calculation or carrier inventory reconciliation is attempted.

### Combat and service

Each recognized conflict zone drop supplies an independent source identity, even at the same location and intensity. The first subsequent qualifying award or explicit kill establishes participation. Leaving, death or restarting clears the zone. Combat outside identified zones uses contiguous vessel, mode and location evidence. Faction relationships come from the award. Redemptions retain independent amounts and never add to earned awards. No victory, capital ship destruction or strategic outcome follows from payment alone.

Ship and slot, module identifier and blueprint establish engineering continuity. Missing identity prevents merging. Purchases, swaps, storage, retrieval and sale invalidate affected slots, or the vessel's tracked slots when the affected position is unknown. Unobserved replacements of identical modules remain ambiguous. Details group completed grades by sequence and engineer, showing observed grades only. Existing loadout modifications never count as work. Localized module and effect names are preferred when available. Some journal identifiers have only a readable token fallback.

Current Fleet means no explicit sale was observed. Former Vessels includes explicit sales and trade-ins. Destruction and rebuy alone leave the vessel in the fleet. A shared auxiliary has one target under its first recorded parent. Other parents link to that target. An unparented vehicle retains attribution without a profile link. Historical text preserves names at the time of activity. Navigation uses the numeric vessel identity within the career report.

## Statistical changes from [Assignment 008](Assignment008.md)

| Measure | Counting rule | Demo result |
|---|---|---|
| Construction | One source contribution with at least one positive line counts once. Each positive line still contributes its full quantity. | 562 deliveries, 903 lines, 604,613 t across 43 commodities and 26 projects |
| Engineering | A completed positive grade requires Quality equal to 1 on a grade craft. Repeated completion of the same tracked grade adds nothing. | 133 completed grades across 433 craft records |
| Experimental effects | ApplyExperimentalEffect records an application. ExperimentalEffect alone describes the current effect. Application records can repeat full grade quality. | 23 applications, including 21 with full quality. Of 154 full-quality records, 133 were grade crafts |
| Credited enemy ship destructions | One ordinary FactionKillBond with vessel attribution outside walking context credits a destruction, including assistance. This does not establish a final blow. | 395 credits for destructions. Seven capital bonds, 234 bounty awards and all redemptions excluded |
| Outfitting | Module purchases remain separate from other recorded module changes. | 214 purchases and 327 other changes |

## Verification

A Release rebuild of the 128 authorized Demo journals produced two careers in 2.08 seconds on the development machine. The snapshot occupied 2,446,699 bytes compared with 2,920,144 for the local Assignment 008 baseline. These figures describe one run. The idle follow-up processed zero files.

Comparison of the existing accomplishment measures found changes only to delivery and engineering counts. Travel remained at 2,594 jumps, 74,182.846 LY and 2,638 visits across both careers. Project counts sum to 562. Vessel totals reconciled for construction, purchases, sales, completed grades, effects, ordinary bonds and bounties.

- Purchases remained 904,232 t for 4,273,094,158 cr. Sales remained 289,148 t for 2,830,236,853 cr.
- Ordinary bonds remained 16,530,371 cr, capital bonds 3,500,000 cr and bounties 59,588,872 cr. Participation remained 57 visits. The 31 bond and 25 bounty redemptions stayed independent.
- Two CommunityGoalReward events retained 310,000,000 cr. No participation or Campaign classification was added.

A local verification harness fed the processor four cumulative prefixes of 32 additional journals, serializing and reloading between batches. Final serialized bytes and both HTML strings matched the full rebuild. Automated tests also exercise disk persistence, exclusive locks, failed writes, retry, career separation and rebuilding.

Both generated reports passed duplicate-ID and fragment-target checks across 1,344 vessel links. A synthetic headless Chrome check activated a shared auxiliary link under a former vessel and confirmed all three ancestor sections opened and the target became visible. Manual visual review of every day and browser compatibility testing remain outside these checks.

The Release build, 61 tests, formatting verification and Git whitespace checks passed. See [architecture](Architecture.md) for storage boundaries and [usage](../README.md) for the required version 4 rebuild.
