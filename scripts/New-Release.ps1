<#
.SYNOPSIS
Tests, publishes, zips and checks a release for Windows and Linux; publishes it on GitHub only with -Upload.
.DESCRIPTION
All does everything on this PC and needs WSL. Build tests, builds both ZIPs and checks the one for Windows.
Publish only uploads what Build and Test-LinuxRelease.sh have left in the release folder.
#>
param([switch]$Upload, [ValidateSet('All', 'Build', 'Publish')][string]$Phase = 'All')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$hostProject = Join-Path $root 'Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj'
$testProjects = @(
    'Src\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj',
    'Src\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj',
    'Src\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj',
    'Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj'
)
# One ZIP per system. Files come from scripts\deployment and are placed at the top of the ZIP.
$packages = @(
    [pscustomobject]@{
        Runtime       = 'win-x64'
        Executable    = 'CelloManager.UI.Hosting.exe'
        Files         = @('CelloManager starten.cmd')
        StartScript   = 'CelloManager starten.cmd'
        NumberPattern = '(?m)^set "CELLOMANAGER_STARTSKRIPT=(\d+)"\r?$'
    },
    [pscustomobject]@{
        Runtime       = 'linux-x64'
        Executable    = 'CelloManager.UI.Hosting'
        Files         = @('cellomanager-starten.sh', 'cellomanager.service')
        StartScript   = 'cellomanager-starten.sh'
        NumberPattern = '(?m)^CELLOMANAGER_STARTSKRIPT=(\d+)\r?$'
    }
)
$windowsPackage, $linuxPackage = $packages

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Assert-ExitCode([string]$Command) {
    if ($LASTEXITCODE -ne 0) {
        throw "'$Command' failed with exit code $LASTEXITCODE."
    }
}

function Get-ReleaseVersion {
    [xml]$props = Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw
    $version = "$($props.Project.PropertyGroup.Version)".Trim()
    if ($version -notmatch '^\d+\.\d+\.\d+$') {
        throw "Version '$version' in Directory.Build.props is not of the form 1.2.3."
    }

    return $version
}

function Get-ReleaseNotes([string]$Version) {
    $changelog = Get-Content -LiteralPath (Join-Path $root 'CHANGELOG.md') -Raw -Encoding UTF8
    $heading = '^## \[' + [regex]::Escape($Version) + '\] - \d{4}-\d{2}-\d{2}[ \t]*\r?$'
    $match = [regex]::Match($changelog, "(?ms)$heading(.*?)(?=^## \[|\z)")
    if (-not $match.Success -or [string]::IsNullOrWhiteSpace($match.Groups[1].Value)) {
        throw "CHANGELOG.md has no section with content for version $Version."
    }

    return $match.Groups[1].Value.Trim()
}

function Get-StartScriptNumber($Package) {
    $script = Get-Content -LiteralPath (Join-Path $root "scripts\deployment\$($Package.StartScript)") -Raw
    $match = [regex]::Match($script, $Package.NumberPattern)
    if (-not $match.Success) {
        throw "$($Package.StartScript) has no number."
    }

    return $match.Groups[1].Value
}

function Assert-CleanAndPushed {
    $changes = git status --porcelain
    Assert-ExitCode 'git status'
    if ($changes) {
        throw 'The working tree has uncommitted changes.'
    }

    $head = git rev-parse HEAD
    Assert-ExitCode 'git rev-parse HEAD'
    $remote = git rev-parse origin/master
    Assert-ExitCode 'git rev-parse origin/master'
    if ($head -ne $remote) {
        throw "HEAD ($head) differs from origin/master ($remote)."
    }

    return $head
}

function Assert-NotReleased([string]$Tag) {
    $localTags = git tag --list
    Assert-ExitCode 'git tag'
    if ($localTags -contains $Tag) {
        throw "Tag $Tag already exists."
    }

    $json = gh release list --limit 100 --json tagName
    Assert-ExitCode 'gh release list'
    $releases = "$json" | ConvertFrom-Json
    if (@($releases | ForEach-Object { $_.tagName }) -contains $Tag) {
        throw "A release for $Tag already exists."
    }
}

function Assert-UploadAllowed([string]$Tag) {
    gh auth status
    Assert-ExitCode 'gh auth status'
    $branch = git branch --show-current
    Assert-ExitCode 'git branch'
    if ($branch -ne 'master') {
        throw "Releases are uploaded from 'master' only, not from '$branch'."
    }

    git fetch origin --tags
    Assert-ExitCode 'git fetch'
    $null = Assert-CleanAndPushed
    Assert-NotReleased $Tag
}

function Start-TestProject([string]$Project, [string]$LogDirectory) {
    $name = [IO.Path]::GetFileNameWithoutExtension($Project)
    $log = Join-Path $LogDirectory "$name.log"
    $errorLog = Join-Path $LogDirectory "$name.err.log"
    $arguments = @('test', '--project', "`"$(Join-Path $root $Project)`"", '-c', 'Release', '--no-build')
    $process = Start-Process dotnet -ArgumentList $arguments -WorkingDirectory $root -PassThru -NoNewWindow `
        -RedirectStandardOutput $log -RedirectStandardError $errorLog
    # Windows PowerShell only reports the exit code if the handle was read while the process was running.
    $null = $process.Handle
    return [pscustomobject]@{ Name = $name; Process = $process; Log = $log; ErrorLog = $errorLog }
}

function Invoke-Tests([string]$LogDirectory) {
    dotnet build (Join-Path $root 'CelloManager.slnx') -c Release | Out-Host
    Assert-ExitCode 'dotnet build'
    $null = New-Item -ItemType Directory -Force $LogDirectory
    $runs = @($testProjects | ForEach-Object { Start-TestProject $_ $LogDirectory })
    $runs | ForEach-Object { $_.Process.WaitForExit() }
    foreach ($run in $runs) {
        Write-Host "$($run.Name): exit code $($run.Process.ExitCode)"
    }

    $failed = @($runs | Where-Object { $_.Process.ExitCode -ne 0 })
    foreach ($run in $failed) {
        Write-Host "----- $($run.Name) -----"
        Get-Content -LiteralPath $run.Log, $run.ErrorLog | Out-Host
    }

    if ($failed.Count -gt 0) {
        throw "Tests failed: $(($failed | ForEach-Object { $_.Name }) -join ', ')."
    }
}

function Assert-AppContent([string]$VersionDirectory, [string]$Version, [string]$Executable) {
    foreach ($file in @($Executable, 'CelloManager.UI.Hosting.dll', 'wwwroot\index.html', 'appsettings.json', 'LICENSE', 'LICENSE-LiberationSans.txt')) {
        if (-not (Test-Path -LiteralPath (Join-Path $VersionDirectory $file))) {
            throw "The published application lacks $file."
        }
    }

    # The executable for Linux has no version.
    $productVersion = (Get-Item -LiteralPath (Join-Path $VersionDirectory 'CelloManager.UI.Hosting.dll')).VersionInfo.ProductVersion
    if (-not "$productVersion".StartsWith($Version)) {
        throw "The published application has version '$productVersion' instead of $Version."
    }

    if (Get-ChildItem -LiteralPath $VersionDirectory -Recurse -Filter '*.db') {
        throw 'The published application contains database files.'
    }
}

# Linux needs LF in the start script; Windows gets the files as they are.
function Copy-TextFile([string]$Source, [string]$Destination, $Package) {
    if ($Package.Runtime -like 'win-*') {
        Copy-Item -LiteralPath $Source -Destination $Destination
        return
    }

    [IO.File]::WriteAllText($Destination, [IO.File]::ReadAllText($Source).Replace("`r`n", "`n"))
}

function Publish-App($Package, [string]$AppDirectory, [string]$Version) {
    $versionDirectory = Join-Path $AppDirectory "Versionen\$Version"
    dotnet publish $hostProject -c Release -r $Package.Runtime --self-contained true -o $versionDirectory | Out-Host
    Assert-ExitCode 'dotnet publish'
    Assert-AppContent $versionDirectory $Version $Package.Executable

    foreach ($file in $Package.Files) {
        Copy-TextFile (Join-Path $root "scripts\deployment\$file") (Join-Path $AppDirectory $file) $Package
    }

    Copy-TextFile (Join-Path $root 'README.md') (Join-Path $AppDirectory 'LIESMICH.txt') $Package
    # Without a byte order mark, because the start script reads the first line. CR LF on both systems.
    [IO.File]::WriteAllText((Join-Path $AppDirectory 'Versionen\aktiv.txt'), "$Version`r`n")
}

function New-Package([string]$AppDirectory, [string]$ZipPath) {
    # ZipFile.CreateFromDirectory writes backslashes in Windows PowerShell, which are part of the file names on Linux.
    $archive = [IO.Compression.ZipFile]::Open($ZipPath, 'Create')
    try {
        foreach ($file in Get-ChildItem -LiteralPath $AppDirectory -Recurse -File) {
            $name = $file.FullName.Substring($AppDirectory.Length + 1).Replace('\', '/')
            $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $name)
        }
    }
    finally {
        $archive.Dispose()
    }
}

function Get-ReleaseDirectory([string]$Version) {
    return Join-Path $root "artifacts\release\v$Version"
}

function Get-ZipPath($Package, [string]$Version) {
    return Join-Path (Get-ReleaseDirectory $Version) "CelloManager-$Version-$($Package.Runtime).zip"
}

function Get-Checksum([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}

function Get-FreePort {
    $listener = New-Object System.Net.Sockets.TcpListener ([Net.IPAddress]::Loopback), 0
    $listener.Start()
    $port = $listener.LocalEndpoint.Port
    $listener.Stop()
    return $port
}

function Test-Url([string]$Url) {
    try {
        return (Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200
    }
    catch {
        return $false
    }
}

function Wait-ForApp([Diagnostics.Process]$Process, [string]$BaseUrl) {
    $deadline = (Get-Date).AddSeconds(60)
    while ((Get-Date) -lt $deadline) {
        if ($Process.HasExited) {
            throw 'The published application exited during the smoke test.'
        }

        if ((Test-Url "$BaseUrl/health") -and (Test-Url "$BaseUrl/")) {
            return
        }

        Start-Sleep -Milliseconds 500
    }

    throw "The published application did not answer within 60 seconds at $BaseUrl."
}

# The service worker caches all of its files or none, so a single missing one prevents its installation.
function Assert-ServiceWorkerAssets([string]$BaseUrl) {
    $manifest = (Invoke-WebRequest -Uri "$BaseUrl/service-worker-assets.js" -UseBasicParsing -TimeoutSec 5).Content
    $json = $manifest.Substring($manifest.IndexOf('{')).TrimEnd().TrimEnd(';')
    # Source maps are not published; service-worker.published.js skips them as well.
    $urls = @(($json | ConvertFrom-Json).assets | ForEach-Object { $_.url } | Where-Object { $_ -notlike '*.map' })
    if ($urls.Count -eq 0) {
        throw 'The service worker has no files to cache.'
    }

    $missing = @($urls | Where-Object { -not (Test-Url "$BaseUrl/$_") })
    if ($missing.Count -gt 0) {
        throw "The service worker cannot be installed, because these files are missing: $($missing -join ', ')."
    }
}

function Remove-TestDirectory([string]$Path) {
    # Ended processes release their files with a short delay.
    for ($attempt = 1; Test-Path -LiteralPath $Path; $attempt++) {
        try {
            Remove-Item -LiteralPath $Path -Recurse -Force
        }
        catch {
            if ($attempt -ge 20) {
                throw
            }

            Start-Sleep -Milliseconds 250
        }
    }
}

function Test-App([string]$ZipPath, [string]$LogDirectory) {
    if (Get-Process 'CelloManager.UI.Hosting' -ErrorAction SilentlyContinue) {
        throw 'The smoke test needs the start script, which refuses to run while another CelloManager is running.'
    }

    $testDirectory = Join-Path ([IO.Path]::GetTempPath()) "cello release $([Guid]::NewGuid().ToString('N'))"
    $databaseDirectory = Join-Path $testDirectory 'Daten'
    $process = $null
    try {
        [IO.Compression.ZipFile]::ExtractToDirectory($ZipPath, $testDirectory)
        $port = Get-FreePort
        $command = "/d /s /c `"`"$testDirectory\$($windowsPackage.StartScript)`" --DatabaseDirectory=`"$databaseDirectory`" --urls=http://127.0.0.1:$port`""
        $process = Start-Process "$env:SystemRoot\System32\cmd.exe" -ArgumentList $command -PassThru -NoNewWindow `
            -RedirectStandardOutput (Join-Path $LogDirectory 'smoke.log') `
            -RedirectStandardError (Join-Path $LogDirectory 'smoke.err.log')
        $null = $process.Handle
        Wait-ForApp $process "http://127.0.0.1:$port"
        Assert-ServiceWorkerAssets "http://127.0.0.1:$port"
        Write-Host 'Smoke test passed.'
    }
    finally {
        if ($process -and -not $process.HasExited) {
            & "$env:SystemRoot\System32\taskkill.exe" /pid $process.Id /t /f | Out-Null
            $process.WaitForExit()
        }

        Remove-TestDirectory $testDirectory
    }

    # Publish-Release uploads nothing without this proof.
    [IO.File]::WriteAllText("$ZipPath.checked", "$(Get-Checksum $ZipPath)`n")
}

function Assert-WslAvailable {
    $isAvailable = $false
    if (Get-Command wsl.exe -ErrorAction SilentlyContinue) {
        wsl.exe --exec sh -c 'command -v curl' | Out-Null
        $isAvailable = $LASTEXITCODE -eq 0
    }

    if (-not $isAvailable) {
        throw 'The Linux ZIP is checked in WSL, which needs a distribution with curl.'
    }
}

function Test-LinuxApp([string]$ZipPath, [string]$Version) {
    # Relative paths, because WSL sees the drives in another place.
    $path = $ZipPath.Substring($root.Length + 1).Replace('\', '/')
    wsl.exe --cd $root --exec sh scripts/Test-LinuxRelease.sh $path $Version | Out-Host
    Assert-ExitCode 'Test-LinuxRelease.sh'
}

function Assert-Checked([string]$ZipPath) {
    $proof = "$ZipPath.checked"
    if (-not (Test-Path -LiteralPath $ZipPath) -or -not (Test-Path -LiteralPath $proof)) {
        throw "$(Split-Path -Leaf $ZipPath) is missing or was not checked."
    }

    if ("$(Get-Content -LiteralPath $proof -Raw)".Trim() -ne (Get-Checksum $ZipPath)) {
        throw "$(Split-Path -Leaf $ZipPath) has changed since it was checked."
    }
}

function Publish-Release([string]$Version) {
    $commit = Assert-CleanAndPushed
    $releaseDirectory = Get-ReleaseDirectory $Version
    $builtCommit = "$(Get-Content -LiteralPath (Join-Path $releaseDirectory 'commit.txt') -Raw)".Trim()
    if ($builtCommit -ne $commit) {
        throw "The ZIPs were built from '$builtCommit' instead of $commit."
    }

    $files = foreach ($package in $packages) {
        $zip = Get-ZipPath $package $Version
        Assert-Checked $zip
        # The update on Linux reads the number from this label, because installed Windows versions would show it in the notes.
        if ($package.Runtime -eq $linuxPackage.Runtime) {
            "$zip#$(Split-Path -Leaf $zip) (Startskript $(Get-StartScriptNumber $package))"
        }
        else {
            $zip
        }
    }

    # A single call, so that no ZIP is ever public without the other.
    $tag = "v$Version"
    gh release create $tag @files --target $commit --title "Version $Version" --notes-file (Join-Path $releaseDirectory 'notes.md')
    Assert-ExitCode 'gh release create'
    Write-Host "Release $tag published."
}

function Build-Release([string]$Version) {
    $notes = "$(Get-ReleaseNotes $Version)`n`n<!-- Startskript: $(Get-StartScriptNumber $windowsPackage) -->`n"
    $commit = git rev-parse HEAD
    Assert-ExitCode 'git rev-parse HEAD'
    $releaseDirectory = Get-ReleaseDirectory $Version

    Invoke-Tests "$releaseDirectory-tests"
    if (Test-Path -LiteralPath $releaseDirectory) {
        Remove-Item -LiteralPath $releaseDirectory -Recurse -Force
    }

    foreach ($package in $packages) {
        $appDirectory = Join-Path $releaseDirectory "app-$($package.Runtime)"
        Publish-App $package $appDirectory $Version
        New-Package $appDirectory (Get-ZipPath $package $Version)
    }

    [IO.File]::WriteAllText((Join-Path $releaseDirectory 'notes.md'), $notes)
    [IO.File]::WriteAllText((Join-Path $releaseDirectory 'commit.txt'), "$commit`n")
    Test-App (Get-ZipPath $windowsPackage $Version) $releaseDirectory
}

function Write-Summary([string]$Version) {
    foreach ($package in $packages) {
        $zip = Get-ZipPath $package $Version
        Write-Host "ZIP: $zip"
        Write-Host "Size: $((Get-Item -LiteralPath $zip).Length) bytes"
        Write-Host "SHA-256: $(Get-Checksum $zip)"
    }
}

function Invoke-Release {
    $version = Get-ReleaseVersion
    if ($Upload) {
        Assert-UploadAllowed "v$version"
    }

    if ($Phase -eq 'All') {
        Assert-WslAvailable
    }

    if ($Phase -ne 'Publish') {
        Build-Release $version
    }

    if ($Phase -eq 'All') {
        Test-LinuxApp (Get-ZipPath $linuxPackage $version) $version
    }

    Write-Summary $version
    if ($Upload -and $Phase -ne 'Build') {
        Publish-Release $version
        return
    }

    Write-Host 'Nothing was uploaded.'
}

Push-Location $root
try {
    Invoke-Release
}
finally {
    Pop-Location
}
