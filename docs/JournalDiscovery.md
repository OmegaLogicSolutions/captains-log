# Elite Dangerous journal discovery

## Scope and method

The initial discovery used read-only PowerShell commands against the dedicated demo copy at `%USERPROFILE%\Saved Games\Frontier Developments\Elite Dangerous Demo\`. The original directory was outside scope. The scan enumerated the directory, parsed every journal line as JSON, counted event names and top-level field presence, and compared timestamps within files. Follow-up reads examined representative files and selected events, compared sidecars by event name and timestamp, and checked journal byte-order marks and final bytes. No game data was changed.

All event counts refer to raw journal records. Timestamps in this report are UTC and come from the record body. Event meanings are interpretations based on names, payloads, and adjacent records in the demo. No external specifications were used to validate those meanings.

## Observations

- The directory was accessible and contained 139 files and no subdirectories. The 128 journals total **119,292,902 bytes (113.8 MiB)**. Ten JSON sidecars total 206,502 bytes. The remaining file is an 82-byte lock file.
- The journals contain **247,999 records and 172 distinct case-sensitive event names**. The first and last record timestamps are **2025-11-14T00:38:56Z** and **2026-12-08T07:00:48Z**. After the November file, the next file begins at **2026-06-24T23:35:31Z**.
- File counts by filename month were November 2025 (1), June 2026 (11), July (40), August (26), September (16), October (14), November (14), and December (6).
- All 128 files started with `Fileheader`. All used filename suffix `.01` and header `part: 1`, with language `English/UK` and Odyssey enabled. Seven game versions were observed: 4.2.2.1 (1 file), 4.3.3.0 (11), 4.4.0.1 (1), 4.4.0.2 (9), 4.4.0.3 (57), 4.4.1.1 (29), and 4.4.2.1 (20).
- No blank lines, JSON parse failures, missing timestamps or event names, or backward timestamps within a file were found. The timestamps follow second-resolution UTC format. There were **2,605 adjacent identical lines** within files, including 1,533 `UnderAttack` and 887 `FSSSignalDiscovered` repeats.
- The last event was `Shutdown` in 123 files, `Fileheader` in two, `ShipLocker` in two, and `WingInvite` in one. In `Journal.2026-08-21T214514.01.log`, the final `Shutdown` object parsed successfully without a terminating newline.
- One distinct commander identifier appeared across `NewCommander`, `Commander`, and `LoadGame`. The earliest file has two `NewCommander` events. The identifier and commander name are omitted here.

### Representative files

| File | Game version | Records | Observed contents |
|---|---|---:|---|
| `Journal.2025-11-13T193903.01.log` | 4.2.2.1 | 53 | Two creation records, rank and statistics snapshots, and shutdown. The first record is dated November 14 UTC. |
| `Journal.2026-06-26T182551.01.log` | 4.3.3.0 | 1,683 | Ship redemption, trade promotion, exploration scans, and colonisation contributions. |
| `Journal.2026-08-14T000926.01.log` | 4.4.0.3 | 920 | `Friends` records interleaved with startup events. |
| `Journal.2026-12-07T184813.01.log` | 4.4.2.1 | 2,779 | `GameModeChange`, Powerplay, navigation, and the latest shutdown. |

### Format and variations

The journals are UTF-8 line-delimited JSON with one object per line and no outer array or UTF-8 byte-order mark. Each record carries `timestamp` and `event`. The header also carries `part`, `language`, `Odyssey`, `gameversion`, and `build`. Payloads include nested objects, arrays, coordinates, identifiers larger than 32 bits, and raw tokens accompanied by optional localized display strings.

The following promotion appears at line 135 of `Journal.2026-06-26T182551.01.log`. Whitespace has been compacted.

```json
{"timestamp":"2026-06-27T03:21:41Z","event":"Promotion","Trade":1}
```

`Promotion` carries a field for the relevant discipline, while `Rank` carries multiple disciplines in a snapshot. `Cargo.Inventory` is present in 161 of 4,692 `Cargo` records, `FSDJump.Conflicts` in 297 of 2,594 jumps, and `Statistics.Exobiology` in 155 of 164 snapshots. `ColonisationBeaconDeployed` carries only the common fields.

### Evidence for career reconstruction

| Area | Observed in the demo | Interpretation |
|---|---|---|
| Rank | 23 `Promotion` records across Combat, Trade, Explore, Exobiologist, and Empire. Two successive Explore promotions recorded ranks 1 and 3. | Promotion events can establish milestones. Snapshots can show rank at a point in time. Rank 2 has no explicit timestamp in the example. |
| Wars and campaigns | `Conflicts` entries in travel and location records include faction pairs, stakes, status, and `WonDays`. There were 395 `FactionKillBond` records and examples of combat-bond redemption. | Conflict snapshots establish local context. Bonds support participation in combat involving the recorded factions. Campaign attribution and award-to-redemption matching need further evidence. |
| Colonisation and construction | A system claim preceded a beacon deployment in the same file. There were 562 `ColonisationContribution` and 11,152 `ColonisationConstructionDepot` records. One contribution recorded 304 copper against a market ID. | Contributions provide direct delivery evidence. Depot progress and resource quantities are project snapshots. The beacon's system requires context. |
| Community goals | Six joins, one discard, and two rewards. `CommunityGoal.CurrentGoals` includes `CGID`, `PlayerContribution`, totals, tier, and expiry. | Join, contribution, completion, and payout support separate milestones. Repeated snapshots can show changes in the player's contribution. |
| Ships | A Type-8 redemption produced `ShipyardRedeem` and `ShipRedeemed` in the same second. An Imperial Eagle purchase produced `ShipyardBuy` followed by `ShipyardNew`. The latter event in each pair gives the new ship ID. | Correlate acquisition records before counting ships. Storage, loadout, swap, transfer, sale, and rename records can help reconstruct service history. |
| Exploration and biology | `Scan`, `FSSDiscoveryScan`, `SAAScanComplete`, and `CodexEntry` describe distinct observations. 401 `ScanOrganic` records included 101 `Log`, 200 `Sample`, and 100 `Analyse`. Sale events report proceeds and, for biological data, species and bonus. | Detection, analysis, sale, and credited first discovery need separate evidence. |
| Politics | `PowerplayJoin`, rank and merits events, and collection and delivery events were observed, alongside `Reputation` and mission `FactionEffects`. | A Powerplay pledge and relationships with minor factions or superpowers can be tracked separately. |
| Commerce and statistics | 1,230 `MarketBuy`, 412 `MarketSell`, and 293 `MissionCompleted` records. Statistics snapshots include trading `Highest_Single_Transaction` and exploration `Highest_Payout`. | Transactions support activity totals over the observed history. Statistics can report a lifetime record value without showing its originating event or date. |

### Additional sources

| File | Bytes | Observed payload and potential use |
|---|---:|---|
| `Backpack.json` | 299 | On-foot inventory snapshot. |
| `Cargo.json` | 106 | Vessel, count, and cargo inventory. |
| `FCMaterials.json` | 164 | Fleet carrier material listing. Its record is dated July 2026. |
| `Market.json` | 120,533 | Station commodity listing keyed by market, station, and system. |
| `ModulesInfo.json` | 2,225 | Module list under the event name `ModuleInfo`. |
| `NavRoute.json` | 83 | Navigation snapshot. The copied record is `NavRouteClear`. |
| `Outfitting.json` | 80,366 | Station equipment listing. |
| `ShipLocker.json` | 1,658 | Shipboard personal inventory snapshot. |
| `Shipyard.json` | 999 | Station ship price list. |
| `Status.json` | 69 | A `Status` record with `Flags`. |
| `edmc-journal-lock.txt` | 82 | Contains a path and PID and appears to be an Elite Dangerous Market Connector lock file. The recorded path was never followed. |

All ten JSON sidecars parsed. Nine had exactly one journal match by event name and timestamp. `Status.json` had no matching `Status` event. A matching key is evidence for associating the copied sidecar with a record. One copy of each sidecar is available, so earlier sidecar state cannot be reconstructed from these files alone.

## Journal lifecycle — owner-observed experiments

The project owner documented manual experiments in [Product Definition](ProductDefinition.md#8-journal-lifecycle--experimental-findings). These observations describe the tested environment. This documentation assignment did not repeat the experiments.

| Experiment or condition | Owner-observed result |
|---|---|
| Launch the application without entering gameplay | A journal was created with a `Fileheader`. |
| Exit the application normally | The application logged `Shutdown`. Launch followed by normal exit without gameplay can produce only `Fileheader` and `Shutdown`. |
| Enter normal gameplay | `Commander`, `LoadGame`, and `GameModeChange` were observed. `GameModeChange` may report `GameMode: MainGame`. `LoadGame` includes Commander information and identifies Solo, Private Group, or Open. |
| Return to the main menu | A `Music` event recorded `MusicTrack: MainMenu`. Reentering gameplay continued writing to the same file. |
| Cross local midnight while playing | The date change did not automatically create a new file. |
| Force process termination | No additional terminal record was generated. |
| Remain idle in gameplay | Journal records could continue to accrue. |
| Play the tested training activity | No gameplay journal records were generated. |

**Interpretation.** A file can contain multiple gameplay instances and span multiple local dates. Returning to the main menu does not close the file permanently, and background records alone do not establish meaningful gameplay. The forced termination result does not establish the cause of any particular missing `Shutdown` in the discovery corpus.

**Approved processing policy.** M0 reads complete files. Older journals are eligible regardless of their last event. The newest is deferred unless its last non-empty record is `Shutdown`. See [M0 requirements](Requirements.md). The reproduction procedure below describes the original discovery scan, which predated this policy.

**Unverified and nonblocking.** Size-based rollover, multipart behavior, involuntary disconnection, other possible terminal signals, and whether other training activities behave similarly remain unverified. The owner does not intend to generate excessively large journals deliberately to test rollover.

**Career identity.** The owner confirmed intentional career resets in the development dataset. The prior scan observed two `NewCommander` records and one distinct account identifier. The precise meaning of each record and the evidence needed to locate confirmed career boundaries remain open. The private identifier and character name are omitted.


## Reproducing the discovery

The following PowerShell commands consolidate the procedures used in discovery. Run against the demo copy only. The output uses filenames and aggregate metadata, and omits commander identifiers and raw chat.

```powershell
$demo = Join-Path $env:USERPROFILE 'Saved Games\Frontier Developments\Elite Dangerous Demo'
Get-Item -LiteralPath $demo
$items = @(Get-ChildItem -LiteralPath $demo -Force)
$journals = @($items | Where-Object {
    -not $_.PSIsContainer -and $_.Name -like 'Journal.*.log'
} | Sort-Object Name)
$items | Group-Object { if ($_.PSIsContainer) { '[directory]' } else { $_.Extension } }
$journals | Measure-Object -Property Length -Sum
$items | Where-Object Name -NotLike 'Journal.*.log' | Select-Object Name, Length
$journals | Group-Object { $_.Name.Substring(8, 7) } | Select-Object Name, Count

$eventCounts = [Collections.Generic.Dictionary[string,int]]::new([StringComparer]::Ordinal)
$fields = @{}
$versions = @{}
$ends = @{}
$sidecarMatches = @{}
$utf8 = [Text.UTF8Encoding]::new($false, $true)
foreach ($file in ($items | Where-Object Extension -EQ '.json')) {
    $sidecar = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    $file | Select-Object Name, Length
    $sidecar.PSObject.Properties.Name -join ', '
    $sidecarMatches["$($sidecar.timestamp)|$($sidecar.event)"] = 0
}

$earliest = '9999'
$latest = ''
$total = $blank = $badJson = $missing = $backward = $identical = $badTimestamp = 0
foreach ($file in $journals) {
    $previousTime = $previousLine = $lastEvent = ''
    foreach ($line in [IO.File]::ReadLines($file.FullName, $utf8)) {
        if ([string]::IsNullOrWhiteSpace($line)) { $blank++; continue }
        try { $record = ConvertFrom-Json -InputObject $line -ErrorAction Stop }
        catch { $badJson++; continue }

        $eventName = [string]$record.event
        $time = [string]$record.timestamp
        if (!$eventName -or !$time) { $missing++; continue }
        if ($time -notmatch '^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\dZ$') { $badTimestamp++ }
        if ($time -lt $previousTime) { $backward++ }
        if ($line -ceq $previousLine) { $identical++ }
        if ($time -lt $earliest) { $earliest = $time }
        if ($time -gt $latest) { $latest = $time }

        $total++
        if (!$eventCounts.ContainsKey($eventName)) {
            $eventCounts[$eventName] = 0
            $fields[$eventName] = @{}
        }
        $eventCounts[$eventName]++
        foreach ($property in $record.PSObject.Properties) {
            $fields[$eventName][$property.Name]++
        }
        if ($eventName -ceq 'Fileheader') {
            $versions["$($record.gameversion) | $($record.build) | $($record.language) | Odyssey=$($record.Odyssey) | part=$($record.part)"]++
        }
        $key = "$time|$eventName"
        if ($sidecarMatches.ContainsKey($key)) { $sidecarMatches[$key]++ }
        $previousTime = $time
        $previousLine = $line
        $lastEvent = $eventName
    }
    $ends[$lastEvent]++
}

[pscustomobject]@{
    Records = $total
    EventTypes = $eventCounts.Count
    EarliestUtc = $earliest
    LatestUtc = $latest
    BlankLines = $blank
    JsonFailures = $badJson
    MissingCommonFields = $missing
    TimestampShapeFailures = $badTimestamp
    BackwardTimestamps = $backward
    AdjacentIdenticalLines = $identical
}
$eventCounts.GetEnumerator() | Sort-Object Key
$versions.GetEnumerator() | Sort-Object Key
$ends.GetEnumerator() | Sort-Object Key
$sidecarMatches.GetEnumerator() | Sort-Object Key
$fields['Cargo']
```

For representative inspection, read each file in the table with `Get-Content -LiteralPath $file.FullName -Encoding UTF8 | ConvertFrom-Json`. Select the first and last timestamps, count rows, and select event names or specific fields for the events of interest. Use `Select-String` on the journal files for line references, keeping the raw results local. To repeat the byte checks, open each file with `[IO.File]::OpenRead()`, compare the first three bytes with 239, 187, and 191, and inspect the final byte for LF (10). Dispose each stream after reading.

## Limitations and proposed follow-up

The demo covers seven game versions, one language and expansion setting, and no observed multipart files. The scan measured top-level field presence across the corpus and inspected selected nested examples. A comprehensive nested field catalogue remains open. The historical gap, repeated creation records, and irregular file endings limit conclusions about career continuity.

Assignment 006 superseded the proposed inventory utility with the [Journal Reader and Diagnostic Utility](Requirements.md). The discovery figures above remain the comparison baseline. Compare journal and record counts, distinct events, and timestamp bounds, taking current source coverage and newest-file eligibility into account. See [Open Questions](OpenQuestions.md) for remaining domain questions.
