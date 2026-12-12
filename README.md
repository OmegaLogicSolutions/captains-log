# Captain's Log

M0 provides a .NET 10 journal library and a console diagnostic utility for read-only inspection of Elite Dangerous historical journals.

## Build and test

```powershell
dotnet build CaptainLog.sln
dotnet test CaptainLog.sln --no-build
```

## Run against the demo dataset

```powershell
$demo = Join-Path $env:USERPROFILE 'Saved Games\Frontier Developments\Elite Dangerous Demo'
dotnet run --project src/CaptainLog.Diagnostics -- "$demo"
dotnet run --project src/CaptainLog.Diagnostics -- "$demo" Promotion 2
```

The arguments are the journal directory, an optional case-sensitive event name, and an optional sample limit from 1 to 100 (default 3). Samples are the first matching records in source order and may contain private gameplay data. Inspect locally. The utility omits samples for `ReceiveText` and `SendText`.

The summary covers successfully read files. Source and file diagnostics go to standard error. Exit code `0` indicates the run completed, which can include a deferred newest file or individual rejected records. Exit code `1` indicates a discovery or file-level processing failure. Exit code `2` indicates invalid arguments.

See the [M0 requirements](docs/Requirements.md) and [architecture](docs/Architecture.md).
