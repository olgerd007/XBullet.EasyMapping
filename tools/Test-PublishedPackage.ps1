[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string] $Version,
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$testRoot = Join-Path $repositoryRoot "artifacts/published-package-smoke/$Version/$([guid]::NewGuid().ToString('N'))"
$consumerRoot = Join-Path $testRoot 'consumer'
$packageCache = Join-Path $testRoot 'packages'
[System.IO.Directory]::CreateDirectory($consumerRoot) | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'tests/PublishedPackageSmoke') -File |
    Where-Object { $_.Extension -in @('.cs', '.csproj') -or $_.Name -eq 'NuGet.Config' } |
    Copy-Item -Destination $consumerRoot
[System.IO.File]::WriteAllText((Join-Path $consumerRoot '.editorconfig'), "root = true`n")

# Keep the downloaded consumer independent of repository build settings and outputs.
$properties = @(
    "-p:PublishedPackageVersion=$Version",
    '-p:ImportDirectoryBuildProps=false',
    '-p:ImportDirectoryBuildTargets=false',
    '-p:ImportDirectoryPackagesProps=false',
    '-p:DisableImplicitNuGetFallbackFolder=true',
    '-p:DisableImplicitLibraryPacksFolder=true'
)
$project = Join-Path $consumerRoot 'PublishedPackageSmoke.csproj'
Write-Output "Testing XBullet.EasyMapping $Version downloaded from nuget.org."
& dotnet restore $project @properties --configfile (Join-Path $consumerRoot 'NuGet.Config') --packages $packageCache --no-http-cache --verbosity minimal
if ($LASTEXITCODE -ne 0) { throw "Restoring the published NuGet consumer failed for $Version." }

& dotnet run --project $project @properties --no-restore --configuration $Configuration --verbosity minimal
if ($LASTEXITCODE -ne 0) { throw "Executing the published NuGet consumer failed for $Version." }

Write-Output "Published package smoke test passed for $Version. Evidence: $testRoot"
