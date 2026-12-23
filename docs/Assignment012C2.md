# Assignment 012C2 — Operational continuity and non-interrupting events

Captain's Log v0.6.1-alpha · snapshot 15 · pending independent review and product-owner acceptance

## July 9 result

One Missions heading spans **21:28–22:52 UTC**. The previous presentation had twelve expandable headings in that interval. Single purchases at 21:51 and 22:23 appeared only in prose and still broke adjacent groups. All purchases now appear in sequence in the expanded operation.

| Observed evidence | Reconciliation |
| --- | --- |
| 16 Carthage purchases | 2,601 t costing 44,516,684 cr. Nine purchases have an individual commodity and quantity match. Seven rely on the wider operation. |
| 16 personal deliveries | 2,601 t. The 400 t Bertrandite purchase at 21:51 precedes deliveries of 20, 172 and 208 t. At 22:18 a 200 t delivery follows an individual 104 t purchase. Equal aggregate quantities cannot establish the source of individual units. |
| Mission lifecycle | Five acceptances in the interval and seven completions worth 192,876,456 cr. Earlier acceptances remain linked. |
| Trade promotion | Entrepreneur at 22:08, individually highlighted between the delivery and completion. |
| Fine | 100 cr at 22:30 at Chu Town, after the 22:23 purchase and before the 22:31 delivery. The service link remains separate from mission rewards. |

The 21:22 construction delivery precedes the operation. Exploration starts at 23:04, followed by cartographic earnings, engineering, workshop visits and later combat. The evening's earlier acceptance records remain separate because construction intervenes.

## Evidence and boundaries

The [012C inventory](Assignment012C.md) still defines the activity categories. These changes supersede its exact-match requirement and automatic interruption by promotions.

- The freight interpreter retires commodity hints at a personal depot transfer. An observed positive delivery with a mission ID, no recorded prior resolution and no positive start market can nominate earlier same-vessel purchases of the same normalized commodity. Collections, cargo resets and competing uses consume or invalidate hints. Wing progress and open missions alone cannot nominate purchases.
- After incidental daily pickups are removed, the association pass checks candidate purchases against subsequent deliveries within the current stretch of work. It accepts an exact or combined quantity match. Repeated personal deliveries with commodity evidence on the same vessel also support unequal amounts. A reverse check prevents a purchase from attaching past a substantive interruption. This is an operation-level inference. No purchase is assigned a mission ID and no inventory balance is reconstructed.
- The grouping pass looks past rank observations and administrative payments only when the underlying activities satisfy the existing compatibility and domain boundary checks. Promotions and Powerplay ranks describe progress. Fines and bounty payments settle liabilities. Voucher redemptions remain earnings. Standalone observations at edges or between unlike operations keep their normal headings.
- Mission detail rows and other expanded operations retain the intervening events in chronological order. The primary operation supplies its overview. Original activities supply the daily and cumulative statistics. Material pickup rules, supporting gathering, workshop and engineering boundaries, separate combat engagements, and construction and carrier compatibility remain in force.
- Death and destruction end the operation. Acquisition, sale, rebuy, naming and auxiliary losses remain separate because they change or document vessel state. First destinations, community rewards, data sales, module changes, engineer contributions and independent sales retain their own evidence and categories. There is no general rule that a small amount, short elapsed time or shared site makes an activity incidental.

### Limitations and review findings

An isolated unequal purchase with no corroborating delivery sequence stays independent. Existing stock or unrelated trading in the same commodity can still produce an apparent match. Missing vessel or cargo evidence, an intervening inventory reset and a finalized gameplay day can prevent association. No time threshold is used. The inference does not establish the supplier of any specific contract.

A small cargo rack purchase on July 26 and individual sales on July 27 might have supported later work. The journals do not establish that intent. Their independent equipment and commerce boundaries remain. No broader module-purpose or campaign inference was added. Individual promotions between unlike activities remain visible, including the two after biological earnings on July 26.

## Whole-day review

Counts cover dated expandable activity headings in local gameplay entries. Daily summaries, itineraries and context sections are excluded. Expanded details were checked for transaction order, changes of work and the observations behind repeated headings.

| Gameplay entry | 012C | 012C2 | Meaningful boundaries retained |
| --- | ---: | ---: | --- |
| July 9 | 39 | 28 | Gathering and earlier contracts separate construction legs. Later vessel changes, workshops, death, destruction, insurance, acquisition, carrier sales and independent commerce remain visible. |
| July 17 | 5 | 5 | Failed missions, construction, engineering and exploration precede the combined construction and carrier operation. The long hauling spans survive. |
| July 26 | 24 | 24 | Biological earnings and promotions, construction, engineering, sale and outfitting remain separate. Different engineers at 06:34 and 06:35 remain distinct. The 07:04–07:41 operation retains both loads and the subsequent contract. |
| July 27 | 28 | 28 | Independent sales, common-workshop multi-vessel changes, construction, carrier work, deliberate gathering and contributions separate different jobs. |
| July 28 | 21 | 21 | The 20:29–22:52 mission run remains intact. Hauling, different workshops, engineering and exploration remain identifiable. The 06:22 promotion separates unlike activities. |
| July 30 | 11 | 11 | Different gathering locations, exploration, an engineer contribution, five sales under one 06:18–06:28 earnings heading, engineering and material trades remain distinguishable. |
| August 1 | 2 | 2 | Outfitting precedes the combined hauling operation. The separate August 1 UTC Guardian gathering case belongs to the July 31 gameplay entry and remains one 03:16–04:40 section. |

The July 17, July 27, July 30 and August 1 entries match the previous HTML exactly. July 26 and July 28 differ only in the wording of purchase evidence. Across the Demo the number of dated activity headings changed from 1,113 to 1,063. There are 32 possible mission supply rows and 21 embedded observations or payments.

## Release verification

- Release build completed with zero warnings and errors. All 157 tests passed, including the original 15 activities, nine groups and six engagements. Formatting verification and Git whitespace checks passed.
- Rebuilt 128 eligible Demo journals for both careers. Snapshot 14 cannot recover discarded supplier candidates or regroup finalized HTML. CLI and extracted desktop refused an incompatible update. The protected rebuild backup matched the saved 012C history by SHA-256. Idle CLI update processed zero journals.
- Staged processing at 32, 64, 96 and 128 journals, with serialization between stages, matched full history bytes and both HTML files. Career and vessel totals, fleet, exploration, travel, mission lifecycle evidence and processed journal sets reconciled against 012C.
- Alias-enabled full reconstruction and idle alias application produced identical reports and unchanged history. The larger career changed under aliases. All 3,750 internal links resolve, IDs are unique and all 5,581 previous event targets remain. The 21 fewer links are repeated vessel references. The set of distinct link destinations is unchanged.
- Isolated headless Chrome and Edge each opened 43 of 43 synthetic links from collapsed sections. The extracted desktop completed a clean update, idle restart, career selection, confirmed rebuild, missing-folder check, incremental update from 96 journals and cancellation check. Desktop history and both reports matched CLI output for full and incremental reconstruction.
- The Windows x64 archive contains the self-contained executable, current guide and runtime notices. SHA-256 for `dist/CaptainLog-v0.6.1-alpha-win-x64.zip` is `8942DE34902E5F9B14AF33F2A1D653345CBF439D7609DEB3823689996CE2056D`. Private comparisons and the prior package are in `output/validation/012C2/`. Current chronicles are in `output/latest/careers/`.

## Complete heading comparison

The tables below follow report order. Times are UTC. A shared row represents an identical heading in both versions. The July 9 replacement spans twelve previous rows.

### July 9

| 012C | 012C2 |
| --- | --- |
| Outfitting · 07-09 18:24–18:26 | Unchanged |
| Construction · 07-09 18:35–18:53 | Unchanged |
| Material gathering · 07-09 18:57–19:04 | Unchanged |
| Construction · 07-09 19:09–19:44 | Unchanged |
| Missions · 07-09 21:05–21:06 | Unchanged |
| Construction · 07-09 21:22 | Unchanged |
| Procurement · 07-09 21:28 | Missions · 07-09 21:28–22:52 |
| Missions · 07-09 21:33–21:35 | Within the same mission operation |
| Procurement · 07-09 21:39–21:40 | Within the same mission operation |
| Missions · 07-09 21:45–21:46 | Within the same mission operation |
| Missions · 07-09 21:56 | Within the same mission operation |
| Procurement · 07-09 22:01 | Within the same mission operation |
| Missions · 07-09 22:08 | Within the same mission operation |
| Promotion · 07-09 22:08 | Within the same mission operation |
| Missions · 07-09 22:08–22:09 | Within the same mission operation |
| Missions · 07-09 22:13–22:19 | Within the same mission operation |
| Fines paid · 07-09 22:30 | Within the same mission operation |
| Missions · 07-09 22:31–22:52 | Within the same mission operation |
| Exploration · 07-09 23:04–23:34 | Unchanged |
| Cartographic data earnings · 07-09 23:46 | Unchanged |
| Engineering · 07-09 23:50 | Unchanged |
| Outfitting · 07-10 00:01–00:08 | Unchanged |
| Engineering · 07-10 00:19–00:25 | Unchanged |
| Exploration · 07-10 00:28–00:44 | Unchanged |
| Outfitting · 07-10 01:23–01:24 | Unchanged |
| Name or registration set · 07-10 01:26 | Unchanged |
| Combat · 07-10 01:33–04:23 | Unchanged |
| Commander death · 07-10 04:31 | Unchanged |
| Ship destroyed · 07-10 04:31 | Unchanged |
| Insurance rebuy · 07-10 04:34 | Unchanged |
| Vessel acquired · 07-10 05:14 | Unchanged |
| Outfitting · 07-10 05:15–05:23 | Unchanged |
| Outfitting · 07-10 05:34 | Unchanged |
| Fleet Carrier Logistics · 07-10 05:34–06:03 | Unchanged |
| Missions · 07-10 06:11–06:12 | Unchanged |
| Fleet Carrier Logistics · 07-10 06:12–06:24 | Unchanged |
| Missions · 07-10 06:32–06:35 | Unchanged |
| Commerce · 07-10 06:43–06:51 | Unchanged |
| Missions · 07-10 06:59–07:07 | Unchanged |

### July 17

| 012C | 012C2 |
| --- | --- |
| Missions · 07-17 16:42 | Unchanged |
| Construction · 07-17 16:53–07-18 00:24 | Unchanged |
| Engineering · 07-18 00:35–00:36 | Unchanged |
| Exploration · 07-18 00:54–01:32 | Unchanged |
| Construction and Fleet Carrier Logistics · 07-18 01:35–08:19 | Unchanged |

### July 26

| 012C | 012C2 |
| --- | --- |
| Exploration · 07-26 14:06–20:31 | Unchanged |
| Missions · 07-26 20:44 | Unchanged |
| Biological data earnings · 07-26 20:47 | Unchanged |
| Promotion · 07-26 20:47 | Unchanged |
| Promotion · 07-26 20:50 | Unchanged |
| Missions · 07-26 21:12–21:22 | Unchanged |
| Construction · 07-26 21:49–22:30 | Unchanged |
| Missions · 07-26 23:45 | Unchanged |
| Engineering · 07-26 23:45 | Unchanged |
| Missions · 07-26 23:50–23:51 | Unchanged |
| Vessel sold · 07-26 23:56 | Unchanged |
| Outfitting · 07-27 00:07–00:09 | Unchanged |
| Exploration · 07-27 00:12–00:19 | Unchanged |
| Missions · 07-27 00:34–00:52 | Unchanged |
| Fleet Carrier Logistics · 07-27 01:13–01:16 | Unchanged |
| Outfitting · 07-27 01:27 | Unchanged |
| Exploration · 07-27 03:25–03:28 | Unchanged |
| Missions · 07-27 03:50–04:53 | Unchanged |
| Outfitting · 07-27 04:58 | Unchanged |
| Missions · 07-27 04:59–06:24 | Unchanged |
| Engineering · 07-27 06:34 | Unchanged |
| Engineering · 07-27 06:35 | Unchanged |
| Outfitting · 07-27 06:40–06:46 | Unchanged |
| Missions · 07-27 07:04–07:41 | Unchanged |

### July 27

| 012C | 012C2 |
| --- | --- |
| Missions · 07-27 17:15–19:51 | Unchanged |
| Exploration · 07-28 00:41–00:56 | Unchanged |
| Outfitting · 07-28 01:03–01:04 | Unchanged |
| Exploration · 07-28 01:22–01:29 | Unchanged |
| Missions · 07-28 01:46–01:58 | Unchanged |
| Commerce · 07-28 02:07 | Unchanged |
| Outfitting · 07-28 02:07 | Unchanged |
| Missions · 07-28 02:07 | Unchanged |
| Engineer contributions · 07-28 02:16 | Unchanged |
| Engineering · 07-28 02:18–02:23 | Unchanged |
| Outfitting · 07-28 02:26 | Unchanged |
| Exploration · 07-28 02:41–02:46 | Unchanged |
| Outfitting · 07-28 03:08–03:09 | Unchanged |
| Commerce · 07-28 03:11 | Unchanged |
| Outfitting · 07-28 03:11–03:14 | Unchanged |
| Construction · 07-28 03:28–03:45 | Unchanged |
| Outfitting · 07-28 04:04–04:06 | Unchanged |
| Fleet Carrier Logistics · 07-28 04:28–06:12 | Unchanged |
| Outfitting · 07-28 06:25 | Unchanged |
| Missions · 07-28 06:26–06:31 | Unchanged |
| Exploration · 07-28 06:34–07:05 | Unchanged |
| Material gathering · 07-28 07:11–07:14 | Unchanged |
| Exploration · 07-28 07:22–07:32 | Unchanged |
| Engineer contributions · 07-28 07:40 | Unchanged |
| Cartographic data earnings · 07-28 07:40 | Unchanged |
| Engineering · 07-28 07:49–07:50 | Unchanged |
| Exploration · 07-28 07:53–07:57 | Unchanged |
| Missions · 07-28 08:03 | Unchanged |

### July 28

| 012C | 012C2 |
| --- | --- |
| Missions · 07-28 20:09 | Unchanged |
| Outfitting · 07-28 20:13–20:15 | Unchanged |
| Exploration · 07-28 20:19–20:24 | Unchanged |
| Missions · 07-28 20:29–22:52 | Unchanged |
| Construction and Fleet Carrier Logistics · 07-28 23:06–07-29 05:39 | Unchanged |
| Missions · 07-29 05:43 | Unchanged |
| Fleet Carrier Logistics · 07-29 05:48 | Unchanged |
| Outfitting · 07-29 06:06 | Unchanged |
| Outfitting · 07-29 06:19 | Unchanged |
| Engineering · 07-29 06:20 | Unchanged |
| Promotion · 07-29 06:22 | Unchanged |
| Cartographic data earnings · 07-29 06:22 | Unchanged |
| Exploration · 07-29 06:28–06:45 | Unchanged |
| Commerce · 07-29 06:51–07:03 | Unchanged |
| Engineering · 07-29 07:05–07:14 | Unchanged |
| Commerce · 07-29 07:20–07:24 | Unchanged |
| Exploration · 07-29 07:35–07:43 | Unchanged |
| Engineering · 07-29 07:52–07:53 | Unchanged |
| Material gathering · 07-29 08:11–08:13 | Unchanged |
| Exploration · 07-29 08:15–08:24 | Unchanged |
| Material gathering · 07-29 08:29 | Unchanged |

### July 30

| 012C | 012C2 |
| --- | --- |
| Missions · 07-30 04:41 | Unchanged |
| Exploration · 07-30 05:09–05:25 | Unchanged |
| Material gathering · 07-30 05:29 | Unchanged |
| Material gathering · 07-30 05:39–05:42 | Unchanged |
| Exploration · 07-30 05:47–06:03 | Unchanged |
| Engineer contributions · 07-30 06:17 | Unchanged |
| Cartographic data earnings · 07-30 06:18–06:28 | Unchanged |
| Engineering · 07-30 06:29 | Unchanged |
| Exploration · 07-30 06:36–06:51 | Unchanged |
| Material gathering · 07-30 06:55 | Unchanged |
| Material trades · 07-30 06:57 | Unchanged |

### August 1

| 012C | 012C2 |
| --- | --- |
| Outfitting · 08-01 16:16 | Unchanged |
| Construction and Fleet Carrier Logistics · 08-01 16:36–19:23 | Unchanged |
