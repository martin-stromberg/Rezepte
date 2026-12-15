<#
.SYNOPSIS
    Verifies that self-contained publish outputs bundle an up-to-date .NET runtime.

.DESCRIPTION
    Reads runtimeOptions.includedFrameworks from <AppName>.runtimeconfig.json in every given publish
    directory and compares Microsoft.NETCore.App and Microsoft.AspNetCore.App against the official
    release metadata of the .NET channel (release-notes/<channel>/releases.json).

    - Older than the newest security release: error (Enforce) or warning (Warn).
    - Older than the newest release, but not missing a security release: warning only.
    - Release metadata unavailable: error (Enforce, fail-closed) or warning (Warn).

    Writes expected and actual versions to the log and, when available, to $GITHUB_STEP_SUMMARY.

.PARAMETER PublishDirectory
    One or more publish directories to check.

.PARAMETER Mode
    Enforce fails the script (exit code 1) on findings; Warn only reports them.

.PARAMETER ReleasesJsonPath
    Local releases.json; when omitted, ReleasesJsonUri is downloaded.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]]$PublishDirectory,

    [ValidateSet('Enforce', 'Warn')]
    [string]$Mode = 'Enforce',

    [string]$AppName = 'Rezepte.Web',

    [string]$Channel = '11.0',

    [string]$ReleasesJsonUri,

    [string]$ReleasesJsonPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$frameworks = [ordered]@{
    'Microsoft.NETCore.App'    = 'runtime'
    'Microsoft.AspNetCore.App' = 'aspnetcore-runtime'
}

$script:failed = $false
$summary = [System.Collections.Generic.List[string]]::new()

function Write-Finding {
    param([string]$Message, [switch]$Blocking)

    if ($Blocking -and $Mode -eq 'Enforce') {
        $script:failed = $true
        Write-Host "::error::$Message"
    }
    else {
        Write-Host "::warning::$Message"
    }
}

function ConvertTo-RuntimeVersion {
    param([string]$Value)

    $version = $null
    if (-not [System.Management.Automation.SemanticVersion]::TryParse($Value, [ref]$version)) {
        throw "Invalid runtime version '$Value'."
    }

    return $version
}

# pwsh -File passes "a,b" as a single string; accept comma-separated lists as well.
$PublishDirectory = @($PublishDirectory | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })

if ([string]::IsNullOrWhiteSpace($ReleasesJsonUri)) {
    $ReleasesJsonUri = "https://builds.dotnet.microsoft.com/dotnet/release-metadata/$Channel/releases.json"
}

$metadata = $null
try {
    if ($ReleasesJsonPath) {
        $metadata = Get-Content -LiteralPath $ReleasesJsonPath -Raw | ConvertFrom-Json
    }
    else {
        $metadata = Invoke-RestMethod -Uri $ReleasesJsonUri -TimeoutSec 60
    }
}
catch {
    $source = if ($ReleasesJsonPath) { $ReleasesJsonPath } else { $ReleasesJsonUri }
    Write-Finding -Blocking "Could not load .NET $Channel release metadata from '$source': $($_.Exception.Message)"
    exit ([int]$script:failed)
}

$releases = @($metadata.releases | Sort-Object { ConvertTo-RuntimeVersion $_.runtime.version } -Descending)
if ($releases.Count -eq 0) {
    Write-Finding -Blocking ".NET $Channel release metadata contains no releases."
    exit ([int]$script:failed)
}

$latest = $releases[0]
$latestSecurity = $releases | Where-Object { $_.security -eq $true } | Select-Object -First 1

$summary.Add("### .NET runtime patch level ($Mode)")
$summary.Add('')
$summary.Add("Newest release: $($latest.'release-version'); newest security release: $(if ($latestSecurity) { $latestSecurity.'release-version' } else { 'none' })")
$summary.Add('')
$summary.Add('| Publish directory | Framework | Bundled | Newest security | Newest |')
$summary.Add('|---|---|---|---|---|')

foreach ($directory in $PublishDirectory) {
    $runtimeConfigPath = Join-Path $directory "$AppName.runtimeconfig.json"
    if (-not (Test-Path -LiteralPath $runtimeConfigPath -PathType Leaf)) {
        Write-Finding -Blocking "$runtimeConfigPath not found."
        continue
    }

    $runtimeConfig = Get-Content -LiteralPath $runtimeConfigPath -Raw | ConvertFrom-Json
    $runtimeOptions = $runtimeConfig.runtimeOptions
    $included = @(if ($runtimeOptions.PSObject.Properties['includedFrameworks']) { $runtimeOptions.includedFrameworks })
    if ($included.Count -eq 0) {
        Write-Finding -Blocking "$runtimeConfigPath has no runtimeOptions.includedFrameworks; the output is not self-contained."
        continue
    }

    foreach ($name in $frameworks.Keys) {
        $property = $frameworks[$name]
        $entry = $included | Where-Object { $_.name -eq $name } | Select-Object -First 1
        $newest = $latest.$property.version
        $newestSecurity = if ($latestSecurity) { $latestSecurity.$property.version } else { $null }

        if ($null -eq $entry) {
            Write-Finding -Blocking "${directory}: $name is not bundled."
            $summary.Add("| $directory | $name | missing | $newestSecurity | $newest |")
            continue
        }

        $bundled = ConvertTo-RuntimeVersion $entry.version
        Write-Host "${directory}: $name bundled $($entry.version), newest security $newestSecurity, newest $newest"
        $summary.Add("| $directory | $name | $($entry.version) | $newestSecurity | $newest |")

        if ($newestSecurity -and $bundled -lt (ConvertTo-RuntimeVersion $newestSecurity)) {
            Write-Finding -Blocking "${directory}: $name $($entry.version) is older than security release $newestSecurity."
        }
        elseif ($bundled -lt (ConvertTo-RuntimeVersion $newest)) {
            Write-Finding "${directory}: $name $($entry.version) is older than the newest release $newest (not a security release)."
        }
    }
}

if ($env:GITHUB_STEP_SUMMARY) {
    $summary | Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY
}

exit ([int]$script:failed)
