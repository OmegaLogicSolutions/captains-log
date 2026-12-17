# Assignment 009A — Exploration and chronicle refinement

## Reading the report

Open the current local acceptance reports under `output/latest/careers/<career>/chronicle.html`. Expand Career statistics → Exploration. Each noteworthy category opens independently. Its entries link to the recorded encounter in the daily body list. The same offline reveal function opens collapsed ancestors for vessel profiles, records and event links. A Back to top link follows each day.

Surveying, mapping, exobiology, noteworthy bodies, system-wide coverage, earnings and records now follow a fixed order. Empty groups are omitted. The career summary retains acquisitions, sales, promotions, awards and redemptions. Module purchases show recorded expenditure. Diagnostic change and transaction counts are omitted from cumulative summaries. Construction expands by system and then by project for the Commander and vessels. System totals sum project tonnage and deliveries. Progress belongs to the individual project, rounded for display. Cumulative names sort alphabetically. The daily sequence stays chronological.

## Engineering findings

The Demo showed Engine Focused grades 1 and 2 on the same power distributor, slot and engineer. BlueprintID changed from 128673740 to 128673741. Assignment 009 interpreted that change as a new instance, so grouping by instance split the work. The named blueprint now establishes the recipe when available. An unnamed recipe still needs matching numeric evidence. Missing module or slot evidence prevents assuming continuity.

Consecutive work on the same instance and recipe with the same engineer and session appears as a single grade range. Activity changes, ship changes, reloads, docking and travel delimit sessions. Explicit replacement and blueprint changes retain distinct identities. Completed grades still require full quality and a changed completed level. Experimental applications retain their names and do not themselves earn grades. No grade zero is assumed. The observed example now reads “Power Distributor — Engine Focused · Grade 1 → 2 · The Dweller”. Only ambiguous slots need distinguishing labels in daily details. Sessions without an observable break cannot reliably be separated.

## Exploration evidence

- The interpreter already uses the parent starship for exploration findings and normalizes their walking state. The continuity regression spans shipboard mapping, landing, deployment, disembarkation and biological analysis. Other domains keep their original walking and engagement boundaries.
- Narrative and details separate surveys completed in this block from surveys begun without a recorded completion here. A completion may relate to work begun earlier. Routine systems share block totals. Individual headings remain for noteworthy bodies, uncharted systems, mapping, first footfall, analysis and exhaustive coverage. Destinations remain standalone milestones. Each body lists singular accomplishments, auxiliary support once, and complete specimen names together.
- First mappings and other mappings are disjoint. The example with 56 full surveys has 11 other mappings and three first mappings, giving 14 mapped celestial bodies. The observed career has 92 other mappings and 257 first mappings, giving 349 total.
- First footfall remains an inference from a matching planetary Scan with WasFootfalled false followed by qualifying OnPlanet Disembark outside a station. An explicitly inaccessible planet, a missing body reference or an ambiguous name cannot establish it. Neither discovery nor mapping status substitutes for that evidence. The report uses “first footfall” throughout. Stale observations and gaps remain possible.
- Complete surveying comes from FSSAllBodiesFound. Other coverage requires a positive consistent count and a fully classified roster. Mapping excludes stars. Surface coverage requires known landability on every planet and a nonempty landable set. Landing, walking and first footfall are tested independently. No previous visitor's actions contribute.
- Unique name-only keys can be promoted to stable system and body identifiers. Matching analysis keys follow that promotion. Conflicting numeric identities stay separate. Name-only evidence with multiple candidates does not select a body. Missing bridges can still split history. Finalized entries retain what was known when they were written. Exact distinct visitation counting is unchanged.

## Storage and rebuild

Version 6 adds the source-linked noteworthy index, body names for identity resolution and engineering session identity. The category count comes from its unique encounter rows. The snapshot holds no raw scans. Older reports lack the required anchors. Back up private output and use the [explicit rebuild procedure](../README.md) with all available journals. No migration or runtime dependencies were introduced. Development comparisons belong under `output/validation/`. Both output locations remain ignored by Git.

## Validation against Assignment 009

The Release build completed without warnings or errors. The suite passed 82 tests, including overlapping accounts, career resets, fallback promotion, ambiguity, grade-specific identifiers, separate sessions, chronology, collapsed links and construction grouping. Formatting and whitespace checks passed.

Using only the authorized Demo, 128 eligible journals produced two career reports. All 25 recorded action categories, applicable vessel measures across ten vessels, project aggregates, discovery counts, landings, species, travel and personal records reconciled with the saved 009 baseline. No Demo statistic changed.

| Check | Result |
|---|---|
| Travel | 2,594 FSD jumps, 74,182.846 LY and 2,638 visits across both careers |
| Engineering | 133 completed grades and 23 experimental applications |
| Surveying | 1,217 surveyed, 1,184 fully surveyed, 94 uncharted systems |
| Celestial bodies | 11,819 unique scanned, 1,251 newly discovered |
| Noteworthy index | 62 water worlds, 11 ammonia worlds, four Earth-like worlds and five black holes. Wolf-Rayet coverage uses synthetic journals. |
| Surface work | 285 landings on 81 distinct bodies, 43 first footfalls, 100 analyses and 36 species |
| Earnings | 105,314,114 cr cartographic and 400,923,400 cr biological, both Commander-only |
| Construction | 604,613 t in 562 deliveries |
| Release rebuild | 2.84 seconds, approximately 70.5 MiB sampled peak working set |
| Snapshot | 5,331,027 bytes, up from 5,273,978 bytes |

A local comparison harness processed cumulative prefixes of 32, 64, 96 and 128 journals with serialized reloads between batches. The final state and both HTML reports matched the full rebuild byte for byte. An idle follow-up processed zero journals and preserved the snapshot hash. The synthetic alternating-account sequence also matched a single rebuild.

Across both acceptance reports all 2,232 internal links resolved and no identifiers were duplicated within either document. Headless Chrome activated all 22 links in a synthetic report after closing every section before each click. Targets included a water world, vessel history, a jump and the top heading. Other browsers and manual review of every generated day remain unverified.
