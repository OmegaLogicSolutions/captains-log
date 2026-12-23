param(
    [ValidateSet('Windows', 'Linux', 'Both')]
    [string]$Target = 'Windows',
    [switch]$Offline
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$desktop = Join-Path $root 'src/CaptainLog.Desktop/CaptainLog.Desktop.csproj'
$cli = Join-Path $root 'src/CaptainLog.Chronicle/CaptainLog.Chronicle.csproj'
$version = ([xml](Get-Content -Raw $desktop)).Project.PropertyGroup.Version
if (!$version -or $version -cne ([xml](Get-Content -Raw $cli)).Project.PropertyGroup.Version) {
    throw 'Desktop and CLI versions must agree.'
}
$stage = Join-Path $root "output/validation/package-$([Guid]::NewGuid().ToString('N'))"
$distribution = (New-Item -ItemType Directory -Path "$root/dist" -Force).FullName
$options = @()
if ($Offline) {
    $cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { "$env:USERPROFILE/.nuget/packages" }
    $options = @('--source', $cache, '-p:NuGetAudit=false')
}

function Copy-RuntimeNotices($project, $rid, $bundle, $packs) {
    $assets = Get-Content -Raw (Join-Path (Split-Path $project) 'obj/project.assets.json') | ConvertFrom-Json
    $dependencies = $assets.project.frameworks.PSObject.Properties.Value.downloadDependencies
    foreach ($pack in $packs) {
        $id = "$pack.Runtime.$rid"
        $dependency = $dependencies | Where-Object name -eq $id | Select-Object -First 1
        if (!$dependency) { throw "Runtime information missing for $id" }
        $runtime = $dependency.version.TrimStart('[').Split(',')[0]
        $path = Join-Path $assets.project.restore.packagesPath "$id/$runtime"
        $license = Get-ChildItem -LiteralPath $path -File | Where-Object BaseName -eq 'LICENSE' | Select-Object -First 1
        if (!$license) { throw "License missing for $id" }
        Copy-Item -LiteralPath $license.FullName -Destination "$bundle/$pack-LICENSE.txt"
        if (Test-Path -LiteralPath "$path/THIRD-PARTY-NOTICES.TXT") {
            Copy-Item -LiteralPath "$path/THIRD-PARTY-NOTICES.TXT" -Destination "$bundle/$pack-NOTICES.txt"
        } elseif ($pack -eq 'Microsoft.NETCore.App') {
            throw "Third-party notices missing for $id"
        }
    }
}

function Publish-Archive($rid, $project, $executable, $packs) {
    $bundle = (New-Item -ItemType Directory -Path "$stage/$rid/bundle" -Force).FullName
    $publish = "$stage/$rid/publish"
    $single = @('-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:EnableCompressionInSingleFile=true')
    dotnet publish $project -c Release -r $rid --self-contained true -o $publish -p:DebugType=None -p:DebugSymbols=false @single @options
    if ($LASTEXITCODE -ne 0) { throw "Publication failed for $rid" }

    # Never archive the publish directory. Only copy the approved payload into a new directory.
    $name = "CaptainLog-v$version-$rid"
    Copy-Item -LiteralPath "$root/docs/AlphaGuide.txt" -Destination "$bundle/README.txt"
    Copy-Item -LiteralPath "$root/LICENSE.md" -Destination "$bundle/LICENSE.md"
    Copy-RuntimeNotices $project $rid $bundle $packs
    if ($rid -eq 'win-x64') {
        $name += '.zip'
        Copy-Item -LiteralPath "$publish/$executable" -Destination "$bundle/CaptainLog.exe"
        $files = @('CaptainLog.exe', 'README.txt', 'LICENSE.md', 'Microsoft.NETCore.App-LICENSE.txt',
            'Microsoft.NETCore.App-NOTICES.txt', 'Microsoft.WindowsDesktop.App-LICENSE.txt')
        if (Test-Path -LiteralPath "$bundle/Microsoft.WindowsDesktop.App-NOTICES.txt") {
            $files += 'Microsoft.WindowsDesktop.App-NOTICES.txt'
        }
        $paths = $files | ForEach-Object { Join-Path $bundle $_ }
        Compress-Archive -LiteralPath $paths -DestinationPath "$stage/$name" -CompressionLevel Optimal
    } else {
        $name += '.tar.gz'
        Copy-Item -LiteralPath "$publish/$executable" -Destination "$bundle/CaptainLog.Chronicle"
        dotnet run --file "$PSScriptRoot/LinuxArchive.cs" -- $bundle "$stage/$name"
        if ($LASTEXITCODE -ne 0) { throw 'Linux archive creation failed.' }
    }
    $archive = Join-Path $distribution $name
    Copy-Item -LiteralPath "$stage/$name" -Destination $archive -Force
    $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $archive).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$archive.sha256", "$hash  $name`n", [Text.Encoding]::ASCII)
    Get-Item -LiteralPath $archive | Select-Object FullName, Length
    Write-Host "$hash  $name"
}

if ($Target -in 'Windows', 'Both') {
    & "$PSScriptRoot/Branding.ps1"
    Publish-Archive 'win-x64' $desktop 'CaptainLog.Desktop.exe' @('Microsoft.NETCore.App', 'Microsoft.WindowsDesktop.App')
}
if ($Target -in 'Linux', 'Both') {
    Publish-Archive 'linux-x64' $cli 'CaptainLog.Chronicle' @('Microsoft.NETCore.App')
}
