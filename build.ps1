<#
.SYNOPSIS
    Builds, tests and packs Anywhere.ArcGIS using the dotnet CLI.

.PARAMETER Configuration
    Build configuration (default: Release).

.PARAMETER Version
    Override the package version (default: value from the project file).

.PARAMETER VersionSuffix
    Optional SemVer pre-release suffix, e.g. 'beta.1'.

.PARAMETER SkipTests
    Skip running the unit tests.

.PARAMETER SkipFormat
    Skip the dotnet format verification step.

.PARAMETER SkipPack
    Skip creating the NuGet package.
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$Version,
    [string]$VersionSuffix,

    [switch]$SkipTests,
    [switch]$SkipFormat,
    [switch]$SkipPack
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$solution = Join-Path $root 'Anywhere.ArcGIS.sln'
$testProject = Join-Path $root 'tests/Anywhere.ArcGIS.Test/Anywhere.ArcGIS.Test.csproj'
$libraryProject = Join-Path $root 'src/Anywhere.ArcGIS/Anywhere.ArcGIS.csproj'
$artifacts = Join-Path $root 'artifacts'

function Invoke-DotNet {
    param([Parameter(Mandatory)][string[]]$Arguments)

    Write-Host "> dotnet $($Arguments -join ' ')"
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments[0]) failed with exit code $LASTEXITCODE."
    }
}

$versionProps = @()
if ($Version) {
    $fullVersion = if ($VersionSuffix) { "$Version-$VersionSuffix" } else { $Version }
    $versionProps = @("-p:Version=$fullVersion")
}

Invoke-DotNet (@('restore', $solution))

$buildArgs = @('build', $solution, '-c', $Configuration, '--no-restore', '--nologo') + $versionProps
Invoke-DotNet $buildArgs

if (-not $SkipFormat) {
    $formatArgs = @('format', $solution, '--verify-no-changes', '--no-restore', '--verbosity', 'minimal')
    Invoke-DotNet $formatArgs
}

if (-not $SkipTests) {
    $testArgs = @('test', '--project', $testProject, '-c', $Configuration, '--no-build', '--nologo') + $versionProps
    Invoke-DotNet $testArgs
}

if (-not $SkipPack) {
    New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
    $packArgs = @('pack', $libraryProject, '-c', $Configuration, '--no-build', '--nologo', '-o', $artifacts) + $versionProps
    Invoke-DotNet $packArgs
}
