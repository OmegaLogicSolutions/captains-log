# Assignment 012 — Explicit Campaigns

## Demo investigation before implementation

Read-only review of the designated Demo found one ColonisationSystemClaim (StarSystem, SystemAddress), one location-free ColonisationBeaconDeployed, 562 ColonisationContribution records (MarketID, Contributions with commodity and amount), and 11,152 ColonisationConstructionDepot snapshots (MarketID, ConstructionProgress, ConstructionComplete, ConstructionFailed, ResourcesRequired). 104 snapshots marked complete, none marked failed. These are observations, not 104 distinct completions.

Docked/Location evidence in the claimed system includes a SurfaceStation with raw StationName beginning with the token $EXT_PANEL_ColonisationShip; and a project name. Many later construction depots share that system address. A later Orbis has two names under one market. Neither a station rename nor a nearby new market establishes project continuity. The claim establishes the initial colonisation undertaking. Use only the explicitly labelled colonisation ship at that address to connect its market. No reliable initiation evidence for the other sites was found.

Six CommunityGoalJoin, one CommunityGoalDiscard (same CGID as a join, no observed rejoin), two CommunityGoalReward (Reward) and 2,319 CommunityGoal events. Non-snapshot events have CGID, Name and System. CurrentGoals contained six distinct numeric CGIDs, including concurrent goals. Observed fields include Title, SystemName, MarketName, Expiry, IsComplete, CurrentTotal, PlayerContribution, NumContributors, TopTier, TopRankSize, PlayerInTopRank, TierReached, PlayerPercentileBand and Bonus. Four last snapshots marked complete, one of those had zero personal contribution. Two remained open at last observation. No reliable contribution unit, explicit collective success flag or evidence that Bonus was paid.

## Recognition and lifecycle

Each Commander career has separate dictionaries. The system address keys the initial claim, even if the site or deliveries are missing. Matching the colonisation ship token and system address is a reconstruction based on the Demo, not a direct claim-to-market field. Keep the first linked market and update readable ship project names at that market. An unlabeled site, beacon, progress snapshot or large delivery alone cannot qualify. Do not transfer ownership to successor stations. Repeated claims for the same system address cannot reliably distinguish separate attempts. The Demo did not provide a reliable abandonment signal. Explicit depot failure and completion are separate from inactivity or a progress percentage.

Community Goals use CGID. Only positive PlayerContribution or a reward qualifies. Preserve the first join per period, first positive amount and time, changed positive values' gameplay days, latest amount and observation time, latest and best numeric bands (smaller is better), tier and expiry. A changed value dates an observation, not necessarily the underlying work. Only IsComplete snapshots supply final personal fields. Completion time means first observation. Missing fields do not erase earlier evidence. No units or collective outcome inferred. Reward-only evidence shows collection and an ended status without claiming a completion time. A discard closes the period. Until an explicit new join, later snapshots can update collective context but do not overwrite withdrawn personal figures. A rejoin starts independent personal figures under the same profile. The journal does not establish whether underlying counters reset. No totals across periods.

Use the last recorded career timestamp to compare scheduled expiry, never system time. Unknown outcomes remain distinct from observed completion. No inference from ordinary activity, missing snapshots or starting another Campaign.

## Persistence and presentation

[Architecture](Architecture.md) describes the render-time insertion marker and entry index. This adds a small lookup and sometimes a pending day, avoiding permanent snapshots, HTML parsing and stale links after late qualification. Day links identify milestones and changed contributions rather than each repeated observation. Existing construction totals and reward accounting are the sole sources of statistical credit. Daily resource lists are direct, cumulative categories retain expansion, and purchases group per supplier with partial expenditure marked. Market sales retain quantities and proceeds. System details order full survey, detailed scans and discoveries before uncharted and coverage findings.

Both hosts use snapshot 9. Preserve the previous application and private output. Check all journals are present before confirming Full Rebuild or using CLI `--rebuild`. Earlier versions lack the necessary evidence and finalized markers. Update refuses incompatible state. Rebuild backs up the previous history before atomic replacement. To recover, copy the appropriate backup as history.json into a separate empty output directory and use the matching application. Missing journals can leave gaps.

## Demo verification

- Rebuilt 128 eligible files and two careers. One initial claim linked to 143 deliveries across seven gameplay days, 173,818 t personally delivered and observed completion. Five qualifying Community Goals included three observed completions and two schedule-only endings. The remaining goal did not qualify.
- Compared the saved Assignment 011A version 8 history with version 9. Serialized full totals including the working day matched per career, covering all 25 action categories, vessel measures, operations, construction, financial amounts and rewards. Fleet, exploration, ledger, finalized day counts, mission outcomes and active-list evidence matched. Combined travel remained 2,594 jumps, 74,182.846 LY and 2,638 visits.
- Serialized reloads at 32, 64, 96 and 128 files matched full history bytes and both reports. An idle CLI run processed zero files. A separate timed Release rebuild matched all three files by SHA-256. The automatic backup matched the saved version 8 state.
- One timed CLI rebuild including launch took 4.92 seconds with 81.33 MiB observed peak working set (20 ms polling). History measured 7,139,375 bytes. Both reports had unique IDs, balanced disclosure counts and all 4,345 internal links resolved.
- Windows x64 and SDK 10.0.405. Release build succeeded with zero warnings or errors. All 114 tests passed, including synthetic zero-delivery, third-party and overlapping projects, later identification, concurrent and repeated goals, expiry, early completion, reward-only, withdrawal and rejoin, career separation, incremental links and older-version protection. Formatting verification passed.

## Local acceptance paths

- `C:\Dev\captains-log\output\latest\careers\CHROME-FARAOH\chronicle.html`
- `C:\Dev\captains-log\output\latest\careers\EXOR-ZERO\chronicle.html`
- `C:\Dev\captains-log\dist\CaptainLog-v0.6.0-alpha-win-x64.zip`

## Closed alpha checks

Ran `scripts/Publish.ps1 -Offline`. The unsigned x64 ZIP is 46,329,968 bytes, SHA-256 `8C20E2896A6E863CB4C13CE961FAF3AD66E4048436718D8FD39EC7A5437DF613`. Verified the extracted 0.6.0-alpha executable, README, two licenses and runtime notices as the only contents.

Ran the extracted app outside the checkout with isolated settings. Version 8 was rejected without changing history. Initial update, restart, idle update, two career choices, confirmed Full Rebuild with backup, unavailable folder, 96-to-128 update, rebuild cancellation and output preference persistence passed. Desktop rebuild and incremental history and both reports matched CLI SHA-256. Chrome and Edge each opened 43/43 synthetic links from collapsed sections with both embedded images loaded. Chrome briefly locked its test output before inspection. Edge logged a named-pipe access diagnostic but produced the expected DOM. No clean-machine or default-browser launch test performed.

Git whitespace checks passed. Private validation files remain under `output/validation/012/`. No external publication. Product-owner review should check the boundary between the initial colonisation undertaking and later independently established depots.
