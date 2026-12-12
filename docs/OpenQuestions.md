# Open questions

This register separates approved decisions from questions that still affect requirements, design, or interpretation. See the [Product Definition](ProductDefinition.md), [M0 requirements](Requirements.md), and [journal discovery](JournalDiscovery.md).

## Resolved decisions

- Assignment 006 establishes M0 as a streaming reader and console diagnostic utility. Earlier journals are eligible even without a terminal `Shutdown`. The newest requires `Shutdown` as its final non-empty record.
- Order journals by filename timestamp and numerical part. Preserve physical record order and report filename ambiguities.
- Keep unknown events and readable events with unusable timestamps available. Diagnose invalid records and distinguish file-level failures from individual record rejections.
- M0 can reread journals each run. Persistent tracking and derived results belong to future chronicle work. Schema inventory, sidecars, and report generation are outside M0.
- Journal files can span sessions and dates. M1 uses local calendar days and retains source UTC timestamps. Menu returns and idle traffic alone do not determine file completion or meaningful activity.
- The owner confirmed intentional career resets. The mapping of individual `NewCommander` records remains unresolved.

## Nonblocking lifecycle questions

The owner identified size-based rollover, multipart behavior, involuntary network disconnection, other terminal indicators, and behavior in other training environments as unverified and nonblocking. The original scan already identifies the three terminal events other than `Shutdown` or `Fileheader` as two `ShipLocker` and one `WingInvite`. This assignment performed no further journal inspection. The observed terminal events establish no cause for those endings.

## Domain questions for later milestones

| Question | Observed basis | Why it matters |
|---|---|---|
| What do individual `NewCommander` events signify, and how can confirmed career boundaries and relationships between accounts, characters, and careers be established? | The owner confirmed intentional resets. Two creation records and one distinct account identifier were observed. Account identifier semantics remain provisional. | Historical results must be attributed to the right career without carrying ranks, counters, or fleet ownership across confirmed resets. |
| How should interrupted sessions and same-day gameplay instances be interpreted for the chronicle? | Five demo files end on events other than `Shutdown`, and the owner observed multiple gameplay instances in one file. | Reconstructing activity context requires more than file boundaries. |
| Which repeated lines represent separate actions in the chronicle? How should same-second records across files be ordered? | Second-resolution timestamps and 2,605 exact adjacent repeats were observed. | Counting each line or deduplicating by timestamp and payload can both distort activity totals. |
| Which event shapes change by build, subtype, locale, expansion, or game mode? | Several payloads have optional fields. The demo covers seven versions and one language and expansion setting. | A catalogue needs to describe observed variants while preserving unfamiliar or missing data in other collections. |
| How should currently observed sidecars be attached to journal history? | Nine sidecars match by event and timestamp. The demo holds one copy of each sidecar. `Status` has no matching journal event. | Incorrect joins can apply current inventory, station listings, or transient state to unrelated past activity. |
| What evidence qualifies activity for a named war or campaign? | Conflicts describe local state, while kill bonds name factions and vouchers report redemption. | The career should distinguish presence, contribution, payout, and eventual outcome, and avoid counting a bond again when redeemed. |
| How should system claims, beacon deployment, construction projects, and transfers of resources be linked? | Claims include a system address, the beacon record carries no location, and contributions and depot snapshots use market IDs. | Correct linkage determines which project received a delivery and how individual contributions relate to project-wide progress. |
| How should community-goal milestones and contribution changes be derived? | The corpus contains joins, repeated snapshots, a discard, and rewards. | Participation, amount contributed, final outcome, and reward collection may have different dates and levels of evidence. |
| What scopes ship IDs and which event sequences describe one acquisition or transfer? | Buy/new and redemption pairs carry complementary fields. Storage, loadout, swap, and transfer events also occur. | Fleet ownership and service history depend on linking the correct ship across records and counting acquisitions once. |
| Which exploration and biology fields establish first-discovery credit? | Body scans, mapping, organic scan stages, Codex entries, and sales capture different observations. | Distinct milestones and counters are needed for detection, mapping, completed analysis, and credited discovery. |
| What is the evidence for political allegiance and contribution over time? | Powerplay pledge and merit records coexist with faction reputation, mission effects, and system influence fields. | The history needs to distinguish player allegiance, player actions, and changes in the wider political state. |
| Which statistics are cumulative counters, point-in-time values, or records? What are their units and reset conditions? | Statistics snapshots contain wealth, totals, maxima, and changing section coverage. | Accurate lifetime totals, trends, and dated personal records depend on metric-specific interpretation and comparison with underlying events. |
| How should quantitative IDs, raw tokens, and localized names be matched across events and eras? | Some identifiers exceed 32 bits. Localized fields are optional, and several events rely on context. | Reliable joins and readable labels depend on preserving identifier precision, key scope, and original values. |
| Which combinations of journal evidence establish category-specific activities, explicit milestones, estimates, and confirmed results? | The demo records separate stages of gameplay, from activity to payout or recognition. | M1 examples and expected results depend on approved event-specific interpretation. |
| Which events and travel modes establish the complete ordered system route, including gaps and missing jump distances? | The discovery documented multiple travel event types, and events can rely on surrounding context. | Travel coverage, visit counts, and distance totals require evidence-based rules. |
| Which events qualify as meaningful activity, and what thresholds and narrative rules apply to inactivity? | Idle records may continue, and the historical gap has no established cause. | These rules determine daily entry inclusion and whether to describe gaps in the narrative. |

## Deferred features

These features have been identified as possible later implementations.

### Communications history

Elite Dangerous journals contain both NPC-generated communications and communications involving actual players.

A potential future feature is the preservation and presentation of meaningful player communications as part of the Commander's historical record.

Areas requiring investigation:

- Distinguishing NPC communications from player communications.
- Identifying incoming and outgoing messages.
- Identifying communication channels and intended recipients.
- Associating communications with locations, sessions, campaigns, and other historical activities.
- Establishing configurable retention and presentation rules.
- Handling communications that cannot be reliably classified.

Do not implement communications history until its requirements have been established and approved.