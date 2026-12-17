# Assignment 008 — Reading the chronicle

## Evidence and limitations

### Career and fleet

Rank observations update the last known standing. Only `Promotion` dates a promotion. Gaps between levels stay gaps. Combat, trade, exploration, exobiology, on-foot combat, CQC and both navies use localized titles when present. The [journal rank appendix](https://elite-journal.readthedocs.io/en/latest/Appendix.html#ranks) supplies fallback indices for the eight disciplines. Higher or unfamiliar indices retain the number. Powerplay rank events include a zero in this corpus and are described as standings. Community goal rewards are dated payouts. The highest single trading transaction is a statistic observed in a snapshot. Neither its date of achievement nor income can be inferred from that snapshot.

Acquisitions use the completion record with the new ship ID. Buy and redemption requests alone cannot establish a new profile. Sales use the sold ID, including an explicit trade-in ID. Naming records can set a name, a registration or both. Changes preserve the career-local ID. Engineering counts craft actions, including repeated rolls, without claiming a grade increase on each roll. Module purchases are dated outfitting evidence. Loadouts, stored ships and existing modifications supply observations only.

An identified launch from a controlled parent adds a historical association. The same auxiliary can appear under multiple ships. Unlinked auxiliaries remain internal. Only one deployment is tracked at a time. Fighter handling and on-foot combat attribution have limited real-world coverage in this collection.

### Freight and construction

Positive transaction counts and explicit totals establish market activity. If a total is absent, a known integer unit price times quantity supplies the value. Missing values remain unavailable. Sales are gross proceeds. Neither average price paid nor a previous purchase proves the acquisition cost of particular units. No profit is calculated.

The latest purchase per commodity retains a ship, system and evidence of subsequent personal travel. A matching sale or contribution in another system on the same vessel can reference it once. Ship changes at the shipyard, cargo transfers, ejections, an empty ship hold and death discard context conservatively. This only establishes a sequence. Cargo sources may be mixed, partial sales can exhaust the hint, and gaps can hide intervening transactions. A project delivery does not establish the purpose of a purchase.

Each positive contribution line counts once. The commodity key normalizes case and the journal's localized-name token wrapper. A market ID identifies a project within a career. This assumes the ID is stable and unreused. A matching market supplies station context. Missing IDs allow career totals without guessing a project. Progress is the last observed fraction, potentially including work by others. Daily reports freeze progress at finalization. The career view can reflect later observations.

### Combat

Awards and redemptions are independent. A bounty uses the total once even if individual factions also appear. A redemption has no earning-vessel attribution. Only explicit `PVPKill` evidence contributes confirmed kills. NPC kill counts, ground kills inferred from rewards, and overall war results remain unknown. Walking excludes ship credit. A conflict-zone drop establishes context. The first combat award or explicit kill there supports one inferred participation before a departure, death, new location, shutdown or new execution. No reliable standalone victory or defeat signal was identified.

Death while controlling a conventional parent supports a ship destruction. Walking, passenger and unknown control do not establish a ship loss. An explicit rebuy decision can identify the ship from that loss. Control still requires the matching loadout or another independent control event. The chronicle makes no claim of permanent loss. Frontier Support restorations may leave no reliable evidence and are not reconciled.

## Demo reconciliation

A separate read-only JSON scan counted event names and summed transaction, contribution and reward fields in the 128 Demo files. The application accepted all 128 and produced two career reports. Counts are for available history only.

| Source observations | Recorded result |
|---|---|
| 173 Rank, 23 Promotion, 5 PowerplayRank | 23 promotions across five disciplines and 5 Powerplay standings |
| 164 Statistics, 2 CommunityGoalReward | Latest trading record and 310,000,000 cr in explicit rewards |
| 8 ShipyardBuy and 8 ShipyardNew, 1 ShipyardRedeem and 1 ShipRedeemed | 9 acquisitions across the paired events |
| 1 ShipyardSell, 18 SetUserShipName, 433 EngineerCraft, 214 ModuleBuy, 696 Loadout | 1 sale, 18 naming or registration records, 433 craft actions, 214 module purchases |
| 1,230 MarketBuy, 412 MarketSell | 904,232 t purchased for 4,273,094,158 cr and 289,148 t sold for 2,830,236,853 cr |
| 562 ColonisationContribution, 11,152 ColonisationConstructionDepot | 903 material lines, 604,613 t, 43 commodities, 26 projects. No tonnage from snapshots |
| 395 FactionKillBond, 7 CapShipBond, 234 Bounty | 16,530,371 cr in faction bonds, 3,500,000 cr in capital ship bonds and 59,588,872 cr in bounties |
| 64 RedeemVoucher | 31 combat bond and 25 bounty redemptions. Five settlement and three codex vouchers excluded |
| 59 Warzone PointRace and 5 ExtremeCZ drops | 57 visits with subsequent combat awards. Seven arrivals alone did not establish participation |
| 5 Died, 5 Resurrect with rebuy | 5 deaths with attributed ship destruction, 5 rebuys costing 19,899,689 cr |

No explicit PvP kill was present. All observed combat awards occurred outside walking context. Synthetic tests cover walking and direct kills. Daily and vessel totals independently matched purchases, sales, construction tonnage, faction bonds, bounties and engineering counts. Commodity and project subtotals each reconciled to 604,613 t. Four runs adding 32 journals each produced byte-identical state and HTML to a full rebuild. An idle run processed zero files.

See [architecture](Architecture.md) for persistence and [usage](../README.md) for rebuild instructions.
