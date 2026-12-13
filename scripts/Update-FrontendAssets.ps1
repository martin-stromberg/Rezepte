<#
.SYNOPSIS
    Installs or verifies the vendored frontend assets under Rezepte.Web/wwwroot/lib.

.DESCRIPTION
    scripts/frontend-assets.json pins every frontend package (npm name, version, tarball integrity)
    and the files copied from it. Without -Verify, the script downloads each tarball from the npm
    registry, checks it against the pinned sha512 integrity, replaces wwwroot/lib/<package> with the
    listed files and records their SHA-256 hashes in the manifest. With -Verify, it only checks that
    the files on disk match the recorded hashes and that no unlisted files exist.

    To update a package, change "version" and "integrity" (npm view <name>@<version> dist.integrity)
    in the manifest, adjust "files" if needed, and run this script without -Verify.
#>
[CmdletBinding()]
param(
    [switch]$Verify,

    [string]$ManifestPath = (Join-Path $PSScriptRoot 'frontend-assets.json'),

    [string]$Registry = 'https://registry.npmjs.org'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
$targetRoot = Join-Path $repositoryRoot $manifest.targetDirectory

function Get-Sha256 {
    param([string]$Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

if ($Verify) {
    $errors = [System.Collections.Generic.List[string]]::new()
    $expected = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)

    foreach ($package in $manifest.packages) {
        foreach ($file in $package.files) {
            $relative = "$($package.name)/$($file.path)"
            [void]$expected.Add($relative)
            $path = Join-Path $targetRoot $relative
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
                $errors.Add("Missing: $relative")
            }
            elseif ((Get-Sha256 $path) -ne $file.sha256) {
                $errors.Add("Hash mismatch: $relative")
            }
        }
    }

    if (Test-Path -LiteralPath $targetRoot) {
        foreach ($item in Get-ChildItem -LiteralPath $targetRoot -Recurse -File) {
            $relative = [System.IO.Path]::GetRelativePath($targetRoot, $item.FullName).Replace('\', '/')
            if (-not $expected.Contains($relative)) {
                $errors.Add("Not listed in manifest: $relative")
            }
        }
    }

    foreach ($message in $errors) {
        Write-Host "::error::$message"
    }

    if ($errors.Count -gt 0) {
        exit 1
    }

    Write-Host "All frontend assets match $ManifestPath."
    exit 0
}

$workDirectory = Join-Path ([System.IO.Path]::GetTempPath()) "rezepte-frontend-assets-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $workDirectory | Out-Null

try {
    foreach ($package in $manifest.packages) {
        $unscopedName = $package.name.Split('/')[-1]
        $tarballUri = "$Registry/$($package.name)/-/$unscopedName-$($package.version).tgz"
        $tarballPath = Join-Path $workDirectory "$unscopedName-$($package.version).tgz"
        Write-Host "Downloading $tarballUri"
        Invoke-WebRequest -Uri $tarballUri -OutFile $tarballPath

        $actualIntegrity = 'sha512-' + [Convert]::ToBase64String(
            [System.Security.Cryptography.SHA512]::HashData([System.IO.File]::ReadAllBytes($tarballPath)))
        if ($actualIntegrity -ne $package.integrity) {
            throw "Integrity mismatch for $($package.name)@$($package.version): expected $($package.integrity), got $actualIntegrity."
        }

        $extractDirectory = Join-Path $workDirectory $unscopedName
        New-Item -ItemType Directory -Path $extractDirectory | Out-Null
        tar -xzf $tarballPath -C $extractDirectory
        if ($LASTEXITCODE -ne 0) {
            throw "Extracting $tarballPath failed."
        }

        $packageTarget = Join-Path $targetRoot $package.name
        if (Test-Path -LiteralPath $packageTarget) {
            Remove-Item -LiteralPath $packageTarget -Recurse -Force
        }

        foreach ($file in $package.files) {
            $source = Join-Path $extractDirectory "package/$($file.path)"
            if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
                throw "$($package.name)@$($package.version) does not contain $($file.path)."
            }

            $destination = Join-Path $packageTarget $file.path
            New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
            Copy-Item -LiteralPath $source -Destination $destination
            $file.sha256 = Get-Sha256 $destination
            Write-Host "  $($package.name)/$($file.path) $($file.sha256)"
        }
    }

    ($manifest | ConvertTo-Json -Depth 5) + "`n" | Set-Content -LiteralPath $ManifestPath -NoNewline -Encoding utf8NoBOM
}
finally {
    Remove-Item -LiteralPath $workDirectory -Recurse -Force -ErrorAction SilentlyContinue
}
