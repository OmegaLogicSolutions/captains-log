# Captain's Log

M0 provides a .NET 10 journal library and a console diagnostic utility for read-only inspection of Elite Dangerous historical journals.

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

Assignment 009A uses snapshot version 6. Versions 1–5 require the explicit rebuild below. Daily headings use local gameplay dates. Expand the interstellar itinerary for dated UTC times, jump endpoints, carrier passages and distances rounded for display. Expand chronological activity blocks for UTC periods and breakdowns. Vessel links open the associated profile, including nested auxiliary vehicles and former vessels. Under Career statistics, expand Exploration to see survey results, mappings, first footfalls, completed analyses, earnings and distance records. Select a record or a vessel lifecycle timestamp to open its historical entry. Expand noteworthy categories to jump to individual bodies. Construction summaries expand by system and project. Each daily entry includes a Back to top link. See [chronicle refinements](docs/Assignment009A.md), [exploration evidence and Demo checks](docs/Assignment009.md) and [earlier activity rules](docs/Assignment008A.md).

**Rebuilding replaces recorded history using only currently available eligible journals.** Back up output first if earlier sources may be missing.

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
