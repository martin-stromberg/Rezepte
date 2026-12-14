<#
.SYNOPSIS
    Verifies that every external GitHub Action is pinned to a full commit SHA.

.DESCRIPTION
    Scans the workflows under .github/workflows and the composite actions under .github/actions
    for `uses:` references. Local actions (`./...`) and container references (`docker://...`)
    are skipped. Every other reference must use a 40-character commit SHA followed by a version
    comment, e.g. `actions/checkout@<sha> # v7.0.1`, so Dependabot can keep both up to date.
    Exits with code 1 and reports each violation as a GitHub Actions error annotation.
#>
[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
)

$ErrorActionPreference = 'Stop'

$files = @(
    Get-ChildItem -Path (Join-Path $RepositoryRoot '.github/workflows') -File -Include '*.yml', '*.yaml' -Recurse
    Get-ChildItem -Path (Join-Path $RepositoryRoot '.github/actions') -File -Include 'action.yml', 'action.yaml' -Recurse -ErrorAction SilentlyContinue
)

$usesPattern = '^\s*(?:-\s+)?uses:\s*(?<ref>[^\s#]+)(?<rest>.*)$'
$pinnedPattern = '^[^@\s]+@[0-9a-f]{40}$'
$versionCommentPattern = '^\s*#\s*v\d'

$violations = 0
$checked = 0
foreach ($file in $files) {
    $relativePath = [System.IO.Path]::GetRelativePath($RepositoryRoot, $file.FullName).Replace('\', '/')
    $lineNumber = 0
    foreach ($line in Get-Content -LiteralPath $file.FullName) {
        $lineNumber++
        if ($line -notmatch $usesPattern) { continue }

        $reference = $Matches['ref'].Trim('"', "'")
        $rest = $Matches['rest']
        if ($reference.StartsWith('./') -or $reference.StartsWith('docker://')) { continue }

        $checked++
        if ($reference -notmatch $pinnedPattern) {
            Write-Host "::error file=$relativePath,line=$lineNumber::External action '$reference' must be pinned to a full commit SHA."
            $violations++
        }
        elseif ($rest -notmatch $versionCommentPattern) {
            Write-Host "::error file=$relativePath,line=$lineNumber::Pinned action '$reference' needs a version comment, e.g. '# v1.2.3'."
            $violations++
        }
    }
}

if ($violations -gt 0) {
    Write-Host "$violations of $checked external action reference(s) are not pinned correctly."
    exit 1
}

Write-Host "All $checked external action reference(s) are pinned to a commit SHA."
