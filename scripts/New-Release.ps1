<#
.SYNOPSIS
Tests, publishes, zips and smoke-tests a release; publishes it on GitHub only with -Upload.
#>
param([switch]$Upload)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$hostProject = Join-Path $root 'Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting\CelloManager.UI.Hosting.csproj'
$testProjects = @(
    'Src\ColloManager.Services.Tests\ColloManager.Services.Tests.csproj',
    'Src\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj',
    'Src\CelloManager.UI.Tests\CelloManager.UI.Tests.csproj',
    'Src\CelloManager.UI.Hosting\CelloManager.UI.Hosting.Tests\CelloManager.UI.Hosting.Tests.csproj'
)
$startScriptName = 'CelloManager starten.cmd'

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

function Get-StartScriptNumber {
    $script = Get-Content -LiteralPath (Join-Path $root "scripts\deployment\$startScriptName") -Raw
    $match = [regex]::Match($script, '(?m)^set "CELLOMANAGER_STARTSKRIPT=(\d+)"\r?$')
    if (-not $match.Success) {
        throw "$startScriptName has no number."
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

function Assert-AppContent([string]$VersionDirectory, [string]$Version) {
    foreach ($file in @('CelloManager.UI.Hosting.exe', 'wwwroot\index.html', 'appsettings.json', 'LICENSE', 'LICENSE-LiberationSans.txt')) {
        if (-not (Test-Path -LiteralPath (Join-Path $VersionDirectory $file))) {
            throw "The published application lacks $file."
        }
    }

    $productVersion = (Get-Item -LiteralPath (Join-Path $VersionDirectory 'CelloManager.UI.Hosting.exe')).VersionInfo.ProductVersion
    if (-not "$productVersion".StartsWith($Version)) {
        throw "The published exe has version '$productVersion' instead of $Version."
    }

    if (Get-ChildItem -LiteralPath $VersionDirectory -Recurse -Filter '*.db') {
        throw 'The published application contains database files.'
    }
}

function Publish-App([string]$ReleaseDirectory, [string]$AppDirectory, [string]$Version) {
    if (Test-Path -LiteralPath $ReleaseDirectory) {
        Remove-Item -LiteralPath $ReleaseDirectory -Recurse -Force
    }

    $versionDirectory = Join-Path $AppDirectory "Versionen\$Version"
    dotnet publish $hostProject -c Release -r win-x64 --self-contained true -o $versionDirectory | Out-Host
    Assert-ExitCode 'dotnet publish'
    Assert-AppContent $versionDirectory $Version

    Copy-Item -LiteralPath (Join-Path $root "scripts\deployment\$startScriptName") -Destination $AppDirectory
    Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination (Join-Path $AppDirectory 'LIESMICH.txt')
    # Without a byte order mark, because the start script reads the first line.
    [IO.File]::WriteAllText((Join-Path $AppDirectory 'Versionen\aktiv.txt'), "$Version`r`n")
}

function New-Package([string]$AppDirectory, [string]$ZipPath, [string]$NotesPath, [string]$Notes) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($AppDirectory, $ZipPath)
    [IO.File]::WriteAllText($NotesPath, $Notes)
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
        $command = "/d /s /c `"`"$testDirectory\$startScriptName`" --DatabaseDirectory=`"$databaseDirectory`" --urls=http://127.0.0.1:$port`""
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
}

function Publish-Release([string]$Version, [string]$ZipPath, [string]$NotesPath) {
    $commit = Assert-CleanAndPushed
    $tag = "v$Version"
    gh release create $tag $zipPath --target $commit --title "Version $version" --notes-file $notesPath
    Assert-ExitCode 'gh release create'
    Write-Host "Release $tag published."
}

function Invoke-Release {
    $version = Get-ReleaseVersion
    $tag = "v$version"
    $notes = "$(Get-ReleaseNotes $version)`n`n<!-- Startskript: $(Get-StartScriptNumber) -->`n"
    if ($Upload) {
        Assert-UploadAllowed $tag
    }

    $releaseDirectory = Join-Path $root "artifacts\release\$tag"
    $appDirectory = Join-Path $releaseDirectory 'app'
    $zipPath = Join-Path $releaseDirectory "CelloManager-$version-win-x64.zip"
    $notesPath = Join-Path $releaseDirectory 'notes.md'

    Invoke-Tests (Join-Path $root "artifacts\release\$tag-tests")
    Publish-App $releaseDirectory $appDirectory $version
    New-Package $appDirectory $zipPath $notesPath $notes
    Test-App $zipPath $releaseDirectory

    if ($Upload) {
        Publish-Release $version $zipPath $notesPath
        return
    }

    Write-Host "ZIP: $zipPath"
    Write-Host "Size: $((Get-Item -LiteralPath $zipPath).Length) bytes"
    Write-Host "SHA-256: $((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash)"
    Write-Host 'Nothing was uploaded.'
}

Push-Location $root
try {
    Invoke-Release
}
finally {
    Pop-Location
}
