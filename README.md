# Captain's Log

Captain's Log is an unofficial Elite Dangerous companion from Omega Logic Solutions. It reconstructs careers from local journal files and produces standalone HTML chronicles. It is not endorsed by Frontier Developments.

## Windows x64 closed alpha

Extract `dist/CaptainLog-v0.6.1-alpha-win-x64.zip` and run `CaptainLog.exe`. See the [alpha guide](docs/AlphaGuide.txt) for updating, choosing a career, rebuilding, recovery and privacy. The ZIP includes its own .NET runtime. Development uses the .NET 10 SDK on Windows.

The desktop application detects Saved Games and Documents through Windows. **For development, select Elite Dangerous Demo and a separate output folder before updating.** Use `output/latest` for acceptance and `output/validation` for temporary comparisons. Directory choices and local diagnostics live in `%LOCALAPPDATA%\CaptainLog`.

## Publish locally

From the root on Windows, run the following with the .NET 10 SDK and PowerShell.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Publish.ps1
```

Use `-Offline` when the matching runtime and SDK packages are cached. The script converts the owner-supplied emblem, publishes the self-contained desktop executable and packages only that executable, the guide and runtime notices. It does not upload anything. See [Assignment 010](docs/Assignment010.md) for verification details.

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
