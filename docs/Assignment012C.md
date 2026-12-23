# Assignment 012C — Activity classification and contextual association

Captain's Log v0.6.1-alpha, snapshot 14. The comparison baseline was the uncommitted 012B2 workspace and its saved acceptance output. All journal checks used the authorized Demo copy or synthetic records.

## Acceptance comparison

Times are UTC. The heading covers the full consecutive operation, including adjacent work beyond the review window.

| Case | 012B2 | 012C |
| --- | --- | --- |
| July 30, Cinder Dock in Shenve | Five sales at 06:18, 06:20, 06:22, 06:27 and 06:28 | One cartographic earnings heading, 06:18–06:28. 249 systems listed under discoveries, 24,114,815 cr including 315,000 cr in discovery bonuses. |
| July 9, Chu Town | Mission headings at 22:31, 22:40–22:41 and 22:51–22:52 with intervening purchases | One 22:31–22:52 group. The 22:45 purchase at Carthage records 164 t of Bertrandite for 2,674,676 cr. The 22:51 delivery and completion retain their contract references. Two contracts completed in the group. |
| July 27, July 26 gameplay entry | Separate purchases and 07:12 and 07:28–07:41 mission headings | One 07:04–07:41 group. Pasteur Hub supplied 384 t and 372 t of Land Enrichment Systems for 1,532,928 and 1,485,024 cr. Both matching deliveries remain visible. The subsequent 81 t contract retains acceptance, collection, delivery and completion. |
| July 9, Project Simstarr | Three bounty headings | One 05:12–05:13 heading for 1,213,228 cr. Faction names were empty. |
| November 15, Hencke Orbital in Sorbago | Two combat bond headings at 23:49 | One heading for 2,460,603 cr. Fire Lotus Coalition accounts for 2,084,329 cr and the unnamed faction for 376,274 cr. |

The five Discovered arrays contain 49, 50, 50, 50 and 50 entries. Each TotalEarnings equals BaseValue plus Bonus. The base sum is 23,799,815 cr. No deduplication or unique-system claim is justified. The renderer aggregates by recorded location, unit, direct faction and broker percentage, with named voucher allocations below the recorded amount. It never applies a broker fee again. Missing financial observations remain unavailable or partial. Organic sales use reported earnings where present and otherwise sum specimen values and bonuses.

Across both careers, chronological headings fell from 1,145 to 1,113. Cartography went from 32 to 21, biology stayed at four, bounties went from 25 to 21 and bonds from 31 to 30. Missions went from 215 to 210 with 14 inferred purchase rows. Commerce went from 96 to 93, procurement from nine to seven and naming from 18 to 12. Depot transfers retire purchase hints that could otherwise be attributed to later market sales.

## Classification and boundaries

| Input | Presentation and reason |
| --- | --- |
| Promotion, Acquisition, Sale, Death, Destruction | Individual milestones preserve rank advances, ownership transitions and separate Commander and vessel losses. |
| Destination, GoalReward | A recognized first visit and a specific community goal payout each mark a distinct achievement. |
| PowerRank, Naming, Rebuy, FighterLoss, SrvLoss and future ordinary actions | Routine. Equal kinds consolidate. Different kinds retain their own labels and meanings. Rank observations alone do not establish promotion. Service history still links individual vessel events. |
| Cartography, Biology, BountyRedemption, BondRedemption | Four income categories separate different evidence, count units and payment sources. Site and faction changes produce breakdowns within the heading. |
| Participation, Bond, CapitalBond, Bounty, PlayerKill | Combat. Engagements retain distinct parts. CreditedDestruction is a derived measure of eligible bonds, never emitted as a separate action. |
| Engineering, Experimental | EngineeringWork. Session, engineer identity, vessel and site changes separate independent work. |
| Outfitting, ModuleChange | Equipment. A shared workshop permits multiple ships. Different workshops or insufficient evidence of a shared stop separate work to avoid conflating visits. |
| Finding | Exploration. Existing significance and incidental survey rules preserve substantive accomplishments while allowing routine transit surveys. |
| Delivery, MarketSale, Purchase | Construction, Commerce and Procurement respectively. Carrier purchases and sales involving a carrier use Carrier. Linked purchases follow the observed destination when supported. Construction and carrier logistics alone can combine as Hauling because they can be legs of one transport operation. |
| Operation with Accepted, Completed, Failed, Abandoned, DepotCollection, DepotDelivery, Redirected | Missions. Redirected remains in mission context, preserving changed instructions without introducing a heading. Individual contracts retain their outcomes. |
| Prospect, Refine, MinedSale | Prospect and Refine use Mining. MinedSale is supplemental work on MarketSale and retains its economic category. |
| Gather | Gathering. Known site changes and signal-source changes distinguish gathering locations. Incidental pickups may accompany another activity or the day. |
| Trade, Rescue, Fines, Bounties, Broker, Contribution, Synthesis, Pledge, PowerDelivery and other work | Services. Only equal work kinds combine because different services have different measures and consequences. |

Career and gameplay day delimit the timeline. Substantive incompatible work ends a group. Route, vessel, mode and engagement can split underlying runs to retain attribution without forcing new headings. The 012B2 boundary-first comparison still governs prose and details. No time window, new dependency, configurable policy or campaign inference was introduced.

## Association and limits

The existing supplier mechanism previously consumed hints only at construction and sale. A personal depot transfer now consumes the same normalized commodity hints. A positive delivery with a mission ID, no known prior resolution, no positive start market and one same-vessel candidate of exactly the delivered quantity can support an inference. A collection retires competing evidence. Wing progress alone supplies no personal delivery. Existing cargo resets still apply.

After daily material extraction, a reverse check retains the proposed mission category only if the delivery is reachable without intervening substantive unrelated work. This avoids a detached purchase appearing as a mission. The original purchase remains in the economic ledger. Mission narrative counts only contract work. Details label the inference alongside observed cost, time, supplier and vessel.

The match cannot prove provenance or rule out pre-existing stock. Multiple purchases, split loads, unknown commodities or vessels, earlier finalized days and independent interruptions can prevent a match. No outstanding contract alone is sufficient. Conservative matching avoids speculative inventory allocation. Broader matching would require a separate product decision.

## Release evidence

- Release build completed with zero warnings and errors. All 152 tests passed. Formatting verification and Git whitespace checks passed.
- Both CLI and extracted Windows desktop rejected the older snapshot on update. A protected CLI rebuild backed up the unchanged version 13 file, verified by SHA-256. Finalized days contain rendered HTML and lack the evidence needed for an in-place correction. Keep old output and rebuild from all available journals.
- Reconstructed 128 completed journals across two careers. Staged processing at 32, 64, 96 and 128 journals with serialization between stages matched full history bytes and both HTML reports. The idle CLI processed zero journals.
- Compared serialized career totals, including per-vessel totals, against 012B2. Fleet, exploration, processed ledger, mission lifecycle evidence, visits, travel and entry counts reconciled. The larger career retained 2,594 jumps and 74,182.846 light years.
- Full alias reconstruction and idle application of aliases produced identical reports with unchanged history. Aliases changed the larger report. All 3,771 internal links resolved with unique IDs and all 5,581 prior event targets survived across full, alias, incremental and desktop outputs.
- Isolated headless Chrome and Edge each opened all 43 links in the synthetic navigation report from collapsed sections. The extracted self-contained desktop completed a clean update, idle restart, career selection, confirmed rebuild, missing-folder handling, 96-to-128 incremental update and rebuild cancellation. Both desktop histories and career reports matched CLI output.
- July 17 construction and combined carrier logistics retained their spans. Daily Materials Gathered remained on 43 days. August 1 gathering retained 03:16–04:40. Combat, exploration, equipment and engineering retained 90, 138, 120 and 56 headings respectively. Existing grouping, campaign, alias and reference regressions ran with the suite.

Windows x64 package `dist/CaptainLog-v0.6.1-alpha-win-x64.zip` has SHA-256 `DA0CC06E31E951B88B4AE47271DADD88AA33DB66DC9453E71B7B208A20D2392E`. Private comparisons remain under `output/validation/012C/`. Acceptance reports are under `output/latest/careers/`. Independent code review and product-owner acceptance remain pending.
