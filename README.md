# Captain's Log

Captain's Log is an unofficial Elite Dangerous companion from Omega Logic Solutions. It reconstructs careers from local journal files and produces standalone HTML chronicles. It is not endorsed by Frontier Developments.

## Closed alpha v0.6.1-alpha

Independent review of Assignment 012L passed. Both archives include the approved [Closed Alpha Evaluation Terms](LICENSE.md) and the applicable third-party licenses and notices.

Both archives are self-contained. No separate .NET installation is required. Obtain the unsigned package and its matching `.sha256` file from the developer. Verify the hash before extracting to a private directory. See the [alpha guide and tester checklist](docs/AlphaGuide.txt) and [release evidence](docs/Assignment012L.md).

### Windows x64 desktop

In PowerShell, run `Get-FileHash .\CaptainLog-v0.6.1-alpha-win-x64.zip -Algorithm SHA256` and compare the result with the supplied checksum. Extract the entire ZIP and double-click `CaptainLog.exe`. Browse to the directory containing journal logs and select a separate writable output folder. Defaults use Windows Saved Games and Documents. **For development, select Elite Dangerous Demo before updating.** Preferences and diagnostic logs live in `%LOCALAPPDATA%\CaptainLog`.

Choose **Update Chronicle** to process completed journals, select a career and choose **Open Chronicle**. Repeat for incremental updates. **Full Rebuild** asks for confirmation and replaces recorded history using the available collection. Review the recovery instructions below first.

### Linux x64 CLI — experimental

An independent reviewer ran the supplied CLI on Debian 13 x86-64 without a separately installed .NET runtime. Synthetic journals passed fresh and incremental processing, idle updates, alias application, read-only source access, invalid path handling, incompatible snapshot refusal and protected Full Rebuild with verified backups. Linux remains experimental. Other distributions, live Proton installations and Windows/Linux output equivalence remain unverified.

Target a .NET 10 supported x86-64 glibc distribution. On Ubuntu 24.04 the [native prerequisites](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu-install#dependencies) include ca-certificates, libc6, libgcc-s1, libgssapi-krb5-2, libicu74, libssl3t64, libstdc++6, tzdata and zlib1g. Package names vary. No musl, ARM or Linux GUI build is supplied.

Run from the download directory and stop if verification fails.

```sh
umask 077
sha256sum -c CaptainLog-v0.6.1-alpha-linux-x64.tar.gz.sha256
```

```sh
mkdir -p "$HOME/captains-log-0.6.1"
tar -xzf CaptainLog-v0.6.1-alpha-linux-x64.tar.gz -C "$HOME/captains-log-0.6.1"
cd "$HOME/captains-log-0.6.1"
```

If the executable bit was lost, run `chmod u+x ./CaptainLog.Chronicle`. Use a filesystem that allows execution. Start as your normal user.

For [Proton](https://github.com/ValveSoftware/Proton/wiki/Proton-FAQ), locate the Steam library containing [Elite Dangerous](https://store.steampowered.com/app/359320/Elite_Dangerous/). A possible location under that library is `steamapps/compatdata/359320/pfx/drive_c/users/steamuser/Saved Games/Frontier Developments/Elite Dangerous`. Library roots, usernames and prefixes vary. For Wine or Lutris check the configured prefix's `drive_c/users/<user>/Saved Games`. Choose the directory containing the journal files themselves. Discovery is nonrecursive.

```sh
journals="/replace/with/your/journal directory"
output="$HOME/captains-log-history"
./CaptainLog.Chronicle "$journals" "$output"
```

Repeat to update, then open `careers/<career>/chronicle.html` in the output directory. For a deliberate rebuild after making a backup, run `./CaptainLog.Chronicle "$journals" "$output" --rebuild`. **The CLI does not ask for confirmation.** Quote paths, use the correct case and keep output outside the journal directory. Use a consistent local time zone for incremental updates.

### Privacy, recovery and feedback

Both platforms process data locally. There is no telemetry or automatic updater. Keep journals, aliases, histories, reports, logs and backups private. Missing or incomplete journals limit coverage. Close the game normally before updating. Preserve all source files. Snapshot 15 is compatible with 012C2. Before rebuilding, copy the entire output folder. Restore a completed backup as `history.json` in an empty output directory and any matching companion as `Aliases.json`. Update with the matching application version to regenerate reports.

Test extraction, first update, career links, idle update, alias edits and recovery on a disposable copy. Report the OS, version, steps, expected result and sanitized error message. Use synthetic examples or minimal redacted journal excerpts with invented identifiers. Remove personal paths, account details, vessel identifiers and messages. Never submit raw logs or reports.

## Publish locally

From the checkout root on Windows with the .NET 10 SDK and Windows PowerShell, build both archives from one unchanged working tree.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Publish.ps1 -Target Both
```

Use `-Target Windows` (default) or `-Target Linux` to regenerate one package. Add `-Offline` when all SDK and runtime packs are cached. The build stages in `output/validation/`, copies only the approved payload into each archive and writes adjacent SHA-256 files in `dist/`. The Linux TAR writer uses the .NET 10 SDK. Nothing is uploaded. Compare both inventories with [Assignment 012L](docs/Assignment012L.md) before distribution.

## Build and test

```powershell
dotnet build CaptainLog.sln
dotnet test CaptainLog.sln --no-build
```

## Generate a career chronicle

Use .NET 10 and PowerShell from the repository root. Supply a journal directory and a dedicated private output directory. Use the same output for subsequent runs of the same collection.

```powershell
$demo = Join-Path $env:USERPROFILE 'Saved Games\Frontier Developments\Elite Dangerous Demo'
dotnet run -c Release --project src/CaptainLog.Chronicle -- "$demo" ./output/latest
```

Open `output/latest/careers/<career>/chronicle.html` locally. Expand vessel service histories, statistics, project contributions and daily activity details or reverse the order of days. Repeat the command to add newly eligible journals. Older sources need not remain available. Keep all output private, including state, temporary files and previous reports.

The desktop and CLI share snapshot version 15. Versions 1–14 require the explicit rebuild below. Keep your prior output and check for missing journals first. [Assignment 012C2](docs/Assignment012C2.md) explains chronological groups, the protected rebuild and acceptance checks. See [Assignment 012A](docs/Assignment012A.md) and the [alpha guide](docs/AlphaGuide.txt) for optional output-folder `Aliases.json`, carrier sales and Campaign status changes. Expand [Campaigns](docs/Assignment012.md) for initial colonisation claims and Community Goals with participation evidence. Follow dated links to the daily chronicle. Expand Missions, Mining, Materials and Services under Career statistics for recorded activity. See [chronicle refinements](docs/Assignment011A.md) and [coverage and evidence](docs/Assignment011.md). Daily headings use local gameplay dates. Expand the interstellar itinerary for dated UTC times, jump endpoints, carrier passages and distances rounded for display. Expand chronological activity blocks for UTC periods and breakdowns. Vessel links open the associated profile, including nested auxiliary vehicles and former vessels. Under Career statistics, expand Exploration to see survey results, mappings, first footfalls, completed analyses, earnings and distance records. Select a record or a vessel lifecycle timestamp to open its historical entry. Expand noteworthy categories to jump to individual bodies. Construction summaries expand by system and project. Each daily entry includes a Back to top link. See [chronicle refinements](docs/Assignment009A.md), [exploration evidence and Demo checks](docs/Assignment009.md) and [earlier activity rules](docs/Assignment008A.md).

**Rebuilding replaces recorded history using only currently available eligible journals.** Keep a separate copy of your output before rebuilding. Both applications save the previous history.json in the output folder's backups directory before replacing it. For recovery, copy a completed backup into a separate empty output folder as history.json and run a normal update with the matching application version.

```powershell
dotnet run -c Release --project src/CaptainLog.Chronicle -- "$demo" ./output/latest --rebuild
```

For development, keep current acceptance reports under `output/latest/` and temporary comparisons under `output/validation/`. The command accepts any dedicated private output directory.

Exit 1 indicates failure. Review diagnostics and rerun normally to repair reports from committed state. Invalid arguments return 2. Earlier files discovered out of order require source review and a rebuild. See [architecture](docs/Architecture.md) for storage and time limitations.

## Run M0 diagnostics against the demo dataset

```powershell
$demo = Join-Path $env:USERPROFILE 'Saved Games\Frontier Developments\Elite Dangerous Demo'
dotnet run --project src/CaptainLog.Diagnostics -- "$demo"
dotnet run --project src/CaptainLog.Diagnostics -- "$demo" Promotion 2
```

The arguments are the journal directory, an optional case-sensitive event name, and an optional sample limit from 1 to 100 (default 3). Samples are the first matching records in source order and may contain private gameplay data. Inspect locally. The utility omits samples for `ReceiveText` and `SendText`.

The summary covers successfully read files. Source and file diagnostics go to standard error. Exit code `0` indicates the run completed, which can include a deferred newest file or individual rejected records. Exit code `1` indicates a discovery or file-level processing failure. Exit code `2` indicates invalid arguments.

See the [M0 requirements](docs/Requirements.md) and [architecture](docs/Architecture.md).
