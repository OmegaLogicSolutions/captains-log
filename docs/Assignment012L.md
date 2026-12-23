# Assignment 012L — Closed alpha release readiness

**Captain's Log v0.6.1-alpha · snapshot 15**

Independent review passed. Windows x64 is ready for the closed alpha. The **experimental Linux x64 CLI** passed independent synthetic-journal verification on Debian 13 without a separately installed .NET runtime. The approved [Closed Alpha Evaluation Terms](../LICENSE.md) accompany both distributions. The release files are ready for the owner's commit, publication and tagging decisions.

## Release files

Each archive has a companion named by appending `.sha256`. Each companion contains the lowercase SHA-256 digest, two spaces and the archive filename. The following values identify this build. Archive timestamps can change on subsequent builds.

| File under dist/ | Bytes | SHA-256 |
| --- | ---: | --- |
| `CaptainLog-v0.6.1-alpha-win-x64.zip` | 46,278,728 | `85a5789b2dd74372c2ddda7a661f40580056f86af3b6df3b2243784370d4facb` |
| `CaptainLog-v0.6.1-alpha-linux-x64.tar.gz` | 32,474,516 | `4942e75f3def1251f9a0b8a57c90a10cfe595b5ff148981a421cd00c35108c3e` |

### Complete archive inventories

Both archives have flat layouts. Only the following members were present. The checksums are distributed alongside the archives.

| Member | Windows ZIP | Linux TAR.GZ |
| --- | --- | --- |
| `CaptainLog.exe` | x64 PE desktop | — |
| `CaptainLog.Chronicle` | — | x86-64 ELF, 0755 |
| `README.txt` | Alpha guide | Alpha guide, 0644 |
| `LICENSE.md` | Closed Alpha Evaluation Terms | Closed Alpha Evaluation Terms, 0644 |
| `Microsoft.NETCore.App-LICENSE.txt` | Included | 0644 |
| `Microsoft.NETCore.App-NOTICES.txt` | Included | 0644 |
| `Microsoft.WindowsDesktop.App-LICENSE.txt` | Included | — |

Both include their runtime. The matching Windows Desktop pack supplies a license and no separate notices file. The script also copies that pack's notices if present in a later SDK. The guide contains the [closed alpha tester checklist](AlphaGuide.txt) and synthetic alias examples.

### Final packaging verification

After independent review, the reviewed archives were repackaged with the updated guide and the owner's unchanged LICENSE.md. No application code was changed or rebuilt. Extracted both final archives, compared their full inventories with the reviewed payloads plus LICENSE.md and verified both guides and licenses against the repository files. Both executables and all third-party licenses and notices matched the reviewed files byte for byte. Confirmed Linux executable mode 0755, document modes 0644 and both new SHA-256 companions. The runtime results below apply to those identical binaries. The final archives were checked by extraction and comparison without repeating the runtime tests.

## Regeneration

Run from the repository root on Windows using the .NET 10 SDK and Windows PowerShell. Keep the source tree unchanged for both targets. Release candidates were generated together from base `71a5bbc` plus the uncommitted 012L changes. The embedded Git revision alone cannot identify uncommitted changes.

```powershell
dotnet build CaptainLog.sln -c Release
dotnet test CaptainLog.sln -c Release --no-build
dotnet format CaptainLog.sln --verify-no-changes --no-restore
git diff --check
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Publish.ps1 -Target Both
```

Use `-Target Windows` or `-Target Linux` instead of `-Target Both` for individual builds. Windows remains the default. A first restore needs access to the corresponding Microsoft runtime and host packs. After caching the packs, the reviewed paired build used `-Target Both -Offline`. The offline option uses the local package cache and disables online NuGet auditing for that publication. It does not constitute a dependency security review.

`scripts/Publish.ps1` rejects different product versions, generates Windows branding for desktop builds, publishes each project for its own runtime identifier, stages only selected files and writes adjacent checksum files. Fresh staging under `output/validation/package-<unique value>/` prevents stale publish output from entering the archives. The script never uploads files. `scripts/LinuxArchive.cs` runs as a .NET 10 file-based application using System.Formats.Tar and GZipStream. It writes regular USTAR members and explicit Unix modes even on a Windows host. No new package reference or archive utility is required to build.

For inspection, use `tar -tf dist/CaptainLog-v0.6.1-alpha-win-x64.zip` and `tar -tvzf dist/CaptainLog-v0.6.1-alpha-linux-x64.tar.gz`. Compare each archive's `Get-FileHash -Algorithm SHA256` result against its companion. On Linux run `sha256sum -c CaptainLog-v0.6.1-alpha-linux-x64.tar.gz.sha256` in the download directory. Verify checksums against trusted copies. These builds are unsigned.

## Platform review

- The CLI targets net10.0 and references CaptainLog.Journals. The desktop targets net10.0-windows and references the CLI project. Windows Forms, shell launching and Windows folder lookup stay in the desktop project. Shared workspace helpers accept supplied paths and use managed filesystem APIs. Neither the CLI nor the journal library requires the desktop host.
- Discovery enumerates the supplied directory's immediate files. It recognizes journal prefixes and extensions case-insensitively, orders timestamps and numeric parts, and rejects ambiguous ordering. The processed ledger retains exact filenames. Keep journal names unchanged. On case-sensitive filesystems use the exact spelling of `Aliases.json`, `history.json` and output paths.
- Source and output must be separate, non-nested directories. The existing checks resolve directory links and reject redirected state and report paths. Use a private local filesystem with read access to journals, write access to output, working file locks and rename support. Do not assume equivalent locking on network shares. Only the user-selected output is updated.
- `History.Initialize` previously used host-specific invalid filename characters. New career names now replace ASCII controls consistently along with spaces and the existing reserved punctuation. Reserved Windows stems and case-insensitive suffix handling remain intact. A regression covers separators, a tab, collision handling and a reserved stem. Stored folder names are unchanged.
- The CLI accepts two required paths and optional `--rebuild`. It uses invariant numeric formatting and the local time zone for gameplay days. Use matching local time zones and journal collections for comparisons. The app retains snapshot 15, existing aliases, output locking, protected rebuilds and backups. No gameplay, grouping or report changes were made.

### Linux inspection and limits

The original Windows host had no registered Linux distribution. The product owner subsequently reported successful independent execution of the supplied Linux distribution on Debian 13 x86-64 with no separate .NET runtime installed. The reviewer used synthetic journals. Linux remains experimental because coverage is limited to this environment and these fixtures.

The extracted 39,504,016-byte executable matched the published binary. The ELF header identifies a little-endian 64-bit x86-64 image with the glibc loader `/lib64/ld-linux-x86-64.so.2`. The dynamic dependency table names the loader, libc, libdl, librt, libgcc_s, libpthread, libm and libstdc++. Load-time inspection cannot establish that dynamically loaded globalization or crypto libraries are available on a tester's host.

Read the embedded single-file manifest, runtime configuration and dependency data. The runtime target is `.NETCoreApp,Version=v10.0/linux-x64` with Microsoft.NETCore.App 10.0.16. The 176 entries comprise 172 runtime assemblies, two application assemblies and two JSON manifests. All 172 runtime names matched the Linux runtime pack's embedded dependency list. Windows-named compatibility assemblies such as WindowsBase come from that pack. There is no Microsoft.WindowsDesktop.App, Windows Forms, CaptainLog.Desktop, test or diagnostics dependency.

The target is x86-64 glibc Linux. See [Microsoft's Ubuntu native dependencies](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu-install) and [single-file extraction guidance](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview). Ubuntu 24.04 is a suggested validation host. Package names vary across distributions. For [Proton prefixes](https://github.com/ValveSoftware/Proton/wiki/Proton-FAQ) locate the library for [Elite Dangerous, Steam app 359320](https://store.steampowered.com/app/359320/Elite_Dangerous/). The [README](../README.md) and guide cover custom Steam libraries, Wine prefixes and quoted arguments. ARM, musl, macOS, a Linux GUI and installers are outside this release.

## Verification record

The original build and verification host ran Windows x64 build 26300, Windows PowerShell 5.1, .NET SDK 10.0.405, runtime packs 10.0.16 and Eastern local time. Validation used only the designated Demo collection and synthetic fixtures. Private records are under `output/validation/012L/`. Windows test executables were extracted into unique temporary directories outside the checkout. No clean Windows machine without a system SDK was available.

| Check | Observed result |
| --- | --- |
| Release solution and test suite | Zero warnings or errors. 158 passed, zero failed or skipped. Solution format verification and Git whitespace checks passed. |
| Both offline publications | Separate Windows and Linux self-contained publications succeeded. Verified both SHA-256 companions, archive inventories, extracted binaries and guides against staging and inspected Linux modes. |
| 012C2 baseline | Fresh processing of 128 completed journals produced the same history bytes and both HTML reports. Normal update of the prior snapshot processed zero journals. No forced rebuild. |
| Staged reconstruction | Serialized checkpoints at 32, 64, 96 and 128 journals matched full history and reports. Career and vessel statistics, fleet, exploration, ledger and mission checks reconciled. |
| Extracted desktop | The reviewed ZIP ran with isolated settings and bundle cache and a deliberately unavailable DOTNET_ROOT. Verified clean update, idle restart, two careers, selection, confirmed rebuild, missing directory error, 96-to-128 incremental processing, cancellation and saved paths. Both desktop reconstructions matched CLI state and reports. |
| Recovery | Desktop rejected legacy snapshot 14 without changing it. Confirmed rebuild backup matched prior state. CLI protected rebuild preserved byte-identical history and alias backups. |
| Aliases | Full reconstruction and applying aliases to an existing idle output produced identical reports and unchanged state. The larger report changed under aliases. |
| Navigation | All 3,750 internal links resolved with unique IDs. All 5,581 prior event targets survived across baseline, full, incremental, desktop and alias checks. Isolated Chrome and Edge each opened 43 of 43 synthetic links from collapsed sections. |
| Linux runtime | Independent Debian 13 x86-64 verification passed fresh processing, incremental processing, idle updates, alias application, read-only source directories, invalid path handling, incompatible snapshot refusal and protected Full Rebuild with verified backups. |

### Remaining Linux coverage

Windows and Linux report equivalence on the same collection and time zone has yet to be established. Other distributions, real Steam/Proton and Wine prefix layouts, and Linux browser navigation remain outside the reported Debian checks. Future platform comparisons should use authorized local fixtures and sanitized findings.

## Repository hygiene, attribution and owner decisions

Reviewed tracked filenames and representative identifier and credential patterns. No tracked raw journals, generated HTML, user alias files, snapshot files, backups, build outputs, test output, private configuration or credentials were identified. This was a working-tree review, not a history-wide secret audit. Extended `.gitignore` for mixed-case journal names, aliases, state and report files outside standard output roots, backups, local logs, settings and credential material. Representative paths passed `git check-ignore`. Packaging relies on explicit inputs independently of Git exclusions.

**Historical documentation warrants privacy review before broader source sharing.** Career names appear in report paths in `docs/Assignment011A.md` lines 22–23, `docs/Assignment012.md` lines 35–36, `docs/Assignment012A.md` lines 73–74 and `docs/Assignment012B.md` lines 82–83. `docs/ProductDefinition.md` line 502 also names a career. Consider replacing those references with neutral examples before expanding access. These files were left intact and are absent from both archives. The packaged alias example now uses fictional data.

The README, desktop, report footer and alpha guide agree on Omega Logic Solutions attribution and unofficial Elite Dangerous companion status without Frontier Developments endorsement. The existing owner-supplied artwork remains unchanged. The approved Captain's Log Closed Alpha Evaluation License is preserved verbatim in the repository and at the root of both archives as LICENSE.md. Microsoft runtime licenses and third-party notices remain separate. No history or visibility changes were made.
