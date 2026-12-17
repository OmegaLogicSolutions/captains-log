# Assignment 009 — Exploration and vessel service records

## Reading the report

Expand Career statistics → Exploration for the current career. The chronicle combines surveying, mapping, discovery and completed biology within each day and primary ship context. Travel, docking, refuelling and moving between a ship, auxiliary and foot can occur within that sequence. A different activity block, including a commercial transaction, engagement, redemption or standalone milestone, separates sequences. Trips have no expedition threshold. Campaigns remain out of scope.

Expand an Exploration block for the system breakdown, individual noteworthy encounters, mappings, first footfalls and biological names. The itinerary remains the jump list. Each record link opens its itinerary row or dated location. The report uses UTC minutes and local gameplay dates. Filename and physical line distinguish simultaneous events.

## Evidence and counting rules

These are accomplishments in the available journals. They require no subsequent sale and make no claim about who eventually received official discovery credit. Death, lost data, competing discoveries and administrative changes do not reverse a recorded action.

| Measure | Evidence and unit |
|---|---|
| Systems surveyed | Distinct systems with a Detailed star or planet Scan or an FSSAllBodiesFound event. The latter independently gives a complete survey once per system. An FSSDiscoveryScan supplies a population only. |
| Bodies scanned | Distinct classified stars and planets observed by Scan, including passive and beacon observations. Detailed scans count distinct bodies with ScanType Detailed. Belt clusters without a classification are excluded. |
| Bodies discovered | First non-beacon Scan with explicit WasDiscovered false and no earlier known discovery. A known ordinary automatic star scan, honk or neutron boost produces no activity by itself. |
| Previously uncharted systems | A positive, consistent population and a first discovery for every classified member. One new planet in a known system is insufficient. This conservative definition misses partial surveys. |
| Noteworthy bodies | One encounter per body from non-beacon scans, regardless of discovery status. Earthlike body, Water world, Ammonia world, H and W/WN/WNC/WC/WO identify the five categories. |
| Mappings | First SAAScanComplete per body. A matching prior Scan with WasMapped false establishes a first mapping. Other mappings include unknown prior status. Previously mapped scans alone confer nothing. |
| Landings | All player-controlled Touchdown events excluding taxi and multicrew, including repeats. Unique landings require an identifiable system and body. Recalled ships are excluded. A landing alone creates no exploration block. |
| Surface visits | OnPlanet Disembark outside a station establishes walking. The first such visit after a matching planetary Scan with WasFootfalled false supports an inferred first footfall. Landability explicitly false precludes that inference. |
| Biology | Only ScanOrganic Analyse completes an analysis. Deduplicate by system, body and variant identifier, falling back to species when the variant is missing. Distinct species use Species, then Species_Localised. Different variants or locations can contribute separate analyses. Missing identity can prevent deduplication. Log and Sample earn nothing. |
| Vessel credit | Individual findings go to the established primary ship at recognition, including while walking or using a deployed auxiliary. Known deployed support is named with its analysis. Missing parent context leaves the finding with the Commander. A different ship revisiting a previously counted discovery receives no duplicate credit. Whole-system coverage awards and uncharted-system recognition belong to the career. |

SystemAddress and BodyID are preferred. ScanOrganic uses numeric Body. Current system context, matching retained landable names and case-normalized names provide fallbacks. Changes in identifier availability, incomplete journals or ambiguous names can split observations. The report retains full localized specimen variants and complements them with available localized species, genus or separate colour fields. It stores no sampling coordinates.

### Coverage and uncertainty

Use FSSDiscoveryScan.BodyCount or FSSAllBodiesFound.Count. Conflicting counts, an incomplete roster or ambiguous star/planet classification prevent coverage awards. Require at least one planet for complete mapping and a personal mapping on each planet. For surface awards every planet must have known landability and at least one must be landable. Check landing, walking and inferred first footfall separately on every landable target. Emit each award only when all its evidence is present, even if the last fact arrives on a later day or vessel. No earlier entry changes.

The Demo has no standalone first-footfall event. A prior scan can become stale before disembarkation or mapping. Other players and missing records can therefore affect inferred firsts. The game may omit scans for known bodies, or supply counts without individual classifications. Completed surveying alone cannot establish exhaustive mapping or visitation. See the [journal exploration fields](https://elite-journal.readthedocs.io/en/latest/Exploration.html) and a [description of the footfall inference](https://dseelinger.github.io/d47/capabilities/callouts.html).

### Sales, travel and destinations

SellExplorationData and MultiSellExplorationData use TotalEarnings when present, otherwise BaseValue plus Bonus. Systems gives the sale count. MultiSell Discovered lists systems with discovery information and cannot reliably establish the size of the entire sale. SellOrganicData uses the sum of BioData Value and Bonus across specimens unless an explicit total exists. Unknown components can leave proceeds unavailable. Bonuses are displayed separately within the receipt. The site comes from station, market or docking context. Neither sale credits a vessel or adds discoveries. See [cartography events](https://elite-journal.readthedocs.io/en/latest/Exploration.html) and [Odyssey events](https://elite-journal.readthedocs.io/en/latest/New%20in%20Odyssey.html).

Location, FSDJump and CarrierJump supply StarPos in light years. Distance from Sol is √(x² + y² + z²). Positive and negative Y supply the extremes relative to the in-game zero plane. Only a confirmed personal FSDJump competes for longest JumpDist. A carrier can establish a geographic record without ship mileage. Ties keep the earlier observation. See the [galaxy map coordinate example](https://elitepve.com/viewtopic.php?p=59597).

The first observed visit to Sagittarius A*, Great Annihilator, Colonia, Beagle Point or Oevasy SG-Y d0 (Ishum’s Reach) earns recognition. Explorer's Anchorage requires the named station in Stuemeae FG-Y d7561. System arrival alone does not establish a station visit. The catalogue uses local names and performs no runtime lookups. References include [EDSM core systems](https://www.edsm.net/en/galactic-routes/show/id/1067/name/Sol%2B--%2BSagittarius%2BA%2A%2B--%2BColonia%2B--%2BSol), [outer destinations](https://www.edsm.net/en/galactic-routes/show/id/1673/name/Beagle%2BPoint%2Bto%2BExplorer%27s%2BAnchorage) and [station location](https://kurultaysc.com/en/guide/elite/explorer-s-anchorage).

## Service and presentation

ShipyardNew and ShipRedeemed establish acquisition. A sale needs an identified sold ship. Starter service and insurance do not create acquisition dates. Former names follow observed changes. Registration updates retain their service timestamps. Expand destructions for dated links and a recorded rebuy cost when the existing loss context identifies the ship. Module expenditure uses recorded BuyPrice. Profile summaries omit low-value transaction counters. Consecutive combat engagements share a section while keeping their own periods, awards and factions. Construction projects show deliveries, tonnes, separate commodity lines and whole-percent progress.

## Validation

Release verification covered 76 tests. A synthetic A → B → A → both sequence used overlapping ship, system, body, biology and destination identifiers. Both reports and serialized state matched a fresh rebuild. A subsequent reset had independent exploration state. Other tests cover working-day continuation, failure and retry, known discoveries, contradictory populations, variant identity, later completion and sale aboard a different ship.

The authorized Demo supplied 128 eligible files and two careers. A local harness processed cumulative prefixes of 32, 64, 96 and 128 files, reloading serialized state between batches. The final snapshot and both reports matched a single rebuild byte for byte. An idle run processed zero journals and left the snapshot hash unchanged.

- The larger career had 1,217 surveyed systems, 1,184 completed surveys, 94 uncharted systems, 11,819 classified bodies observed and 1,251 discoveries. The 82 noteworthy bodies comprised 62 water worlds, 11 ammonia worlds, four Earth-like worlds and five black holes.
- Of 349 mappings, 257 had first-mapping evidence. There were 285 qualifying landings from 299 Touchdown records, 81 unique landing bodies and 43 inferred first footfalls. Seven systems met complete mapping criteria. Four each met the landing, walking and inferred first-footfall criteria.
- The 401 organic scans comprised 101 Log, 200 Sample and 100 Analyse. The result was 100 analyses and 36 species. One single and 31 multi-system cartographic sales yielded 105,314,114 cr. Four organic sales yielded 400,923,400 cr.
- The larger career reached 7,563.83 LY from Sol. Its longest confirmed jump was 80.694 LY. Y extremes were +252.03125 and −1,303.125 LY. The Demo included 17 carrier jumps. No catalogue visits or Wolf-Rayet encounters were found. Synthetic fixtures cover these cases.
- Against a separate 008A rebuild, all 23 existing action measures, project totals, material lines, vessel measures, mileage, distinct systems and visits matched. Both careers together retained 2,594 FSD jumps, 74,182.846 LY and 2,638 visits. Community Goal rewards remain intact.
- One local Release rebuild took 2.75 seconds with about 73.6 MiB sampled peak working set. Snapshot size grew from 2,446,699 to 5,273,978 bytes. These are single-machine observations.
- Both reports had unique HTML identifiers and all 2,041 fragment links resolved. Headless Chrome opened 18 of 18 synthetic links from collapsed sections, including nested former profiles and itinerary rows. Cross-browser behavior and a manual review of every day remain unverified.

Version 5 requires a full explicit rebuild from all available journals. See [usage and backup instructions](../README.md) and [storage design](Architecture.md).
