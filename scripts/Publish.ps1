param([switch]$Offline)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$desktop = Join-Path $root 'src/CaptainLog.Desktop'
$project = Join-Path $desktop 'CaptainLog.Desktop.csproj'
$version = ([xml](Get-Content -Raw $project)).Project.PropertyGroup.Version
$stage = Join-Path $root "output/validation/package-$([Guid]::NewGuid().ToString('N'))"
$bundle = (New-Item -ItemType Directory -Path "$stage/bundle" -Force).FullName
$distribution = (New-Item -ItemType Directory -Path "$root/dist" -Force).FullName
& "$PSScriptRoot/Branding.ps1"
$options = @()
if ($Offline) {
    $cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$env:USERPROFILE/.nuget/packages" }
    $options = @('--source', $cache, '-p:NuGetAudit=false')
}
dotnet publish $project -c Release -r win-x64 --self-contained true -o "$stage/publish" -p:DebugType=None -p:DebugSymbols=false @options
if ($LASTEXITCODE -ne 0) { throw 'Desktop publication failed.' }

# Only explicitly approved files enter the ZIP, even if stale build outputs exist.
Copy-Item -LiteralPath "$stage/publish/CaptainLog.Desktop.exe" -Destination "$bundle/CaptainLog.exe"
Copy-Item -LiteralPath "$root/docs/AlphaGuide.txt" -Destination "$bundle/README.txt"
$assets = Get-Content -Raw "$desktop/obj/project.assets.json" | ConvertFrom-Json
$dependencies = $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies
foreach ($pack in 'Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App') {
    $id = "$pack.Runtime.win-x64"
    $dependency = $dependencies | Where-Object name -eq $id | Select-Object -First 1
    if (!$dependency) { throw "Runtime information missing for $id" }
    $runtime = $dependency.version.TrimStart('[').Split(',')[0]
    $path = Join-Path $assets.project.restore.packagesPath "$id/$runtime"
    $license = Get-ChildItem -LiteralPath $path -File | Where-Object BaseName -eq 'LICENSE' | Select-Object -First 1
    Copy-Item -LiteralPath $license.FullName -Destination "$bundle/$pack-LICENSE.txt"
    if (Test-Path -LiteralPath "$path/THIRD-PARTY-NOTICES.TXT") {
        Copy-Item -LiteralPath "$path/THIRD-PARTY-NOTICES.TXT" -Destination "$bundle/$pack-NOTICES.txt"
    }
}
$zip = Join-Path $distribution "CaptainLog-v$version-win-x64.zip"
Compress-Archive -Path "$bundle/*" -DestinationPath "$stage/package.zip" -CompressionLevel Optimal
Copy-Item -LiteralPath "$stage/package.zip" -Destination $zip -Force
Get-Item -LiteralPath $zip | Select-Object FullName, Length
Get-FileHash -LiteralPath $zip
