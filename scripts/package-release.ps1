[CmdletBinding()]
param(
    [string]$Version = "0.1.6"
)

$ErrorActionPreference = "Stop"

if ($Version -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$') {
    throw "Version must be a semantic version such as 0.1.6 or 0.1.6-rc.1."
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$releaseDirectory = Join-Path $repositoryRoot "release"
$stageDirectory = Join-Path $releaseDirectory "WarSimBettor-$Version-win-x64"
$archivePath = Join-Path $releaseDirectory "WarSimBettor-$Version-win-x64.zip"
$temporaryArchivePath = Join-Path $releaseDirectory "WarSimBettor-$Version-win-x64.tmp.zip"
$projectPath = Join-Path $repositoryRoot "src\WarSimBettor.Game\WarSimBettor.Game.csproj"
$packageCache = Join-Path $env:USERPROFILE ".nuget\packages"

$licenseFiles = @(
    @{
        Package = "monogame.library.openal"
        Version = "1.24.3.2"
        File = "LICENSE"
        Destination = "MonoGame.Library.OpenAL-LICENSE"
    },
    @{
        Package = "monogame.library.sdl"
        Version = "2.32.2.1"
        File = "LICENSE.txt"
        Destination = "MonoGame.Library.SDL-LICENSE.txt"
    },
    @{
        Package = "nvorbis"
        Version = "0.10.4"
        File = "LICENSE"
        Destination = "NVorbis-LICENSE"
    }
)

if (Test-Path -LiteralPath $stageDirectory) {
    Remove-Item -LiteralPath $stageDirectory -Recurse -Force
}
if (Test-Path -LiteralPath $temporaryArchivePath) {
    Remove-Item -LiteralPath $temporaryArchivePath -Force
}
New-Item -ItemType Directory -Path $releaseDirectory -Force | Out-Null

try {
    dotnet publish $projectPath `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        --output $stageDirectory `
        "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed with exit code $LASTEXITCODE."
    }

    if (-not (Test-Path -LiteralPath (Join-Path $stageDirectory "WarSimBettor.Game.exe"))) {
        throw "The published game executable was not found in the staging directory."
    }

    foreach ($document in @("README.md", "CHANGELOG.md", "LICENSE")) {
        Copy-Item -LiteralPath (Join-Path $repositoryRoot $document) -Destination $stageDirectory
    }
    $stagedDocs = Join-Path $stageDirectory "docs"
    New-Item -ItemType Directory -Path $stagedDocs -Force | Out-Null
    foreach ($document in @("AUTHORS.md", "RELEASE.md", "THIRD_PARTY_NOTICES.md")) {
        Copy-Item `
            -LiteralPath (Join-Path $repositoryRoot "docs\$document") `
            -Destination $stagedDocs
    }

    $stagedLicenses = Join-Path $stageDirectory "licenses"
    New-Item -ItemType Directory -Path $stagedLicenses -Force | Out-Null
    foreach ($license in $licenseFiles) {
        $source = Join-Path $packageCache "$($license.Package)\$($license.Version)\$($license.File)"
        if (-not (Test-Path -LiteralPath $source)) {
            throw "Required third-party license file not found: $source"
        }
        Copy-Item -LiteralPath $source -Destination (Join-Path $stagedLicenses $license.Destination)
    }

    Compress-Archive `
        -Path (Join-Path $stageDirectory "*") `
        -DestinationPath $temporaryArchivePath `
        -CompressionLevel Optimal `
        -Force
    Move-Item -LiteralPath $temporaryArchivePath -Destination $archivePath -Force
    Write-Output "Release package created: $archivePath"
}
finally {
    if (Test-Path -LiteralPath $stageDirectory) {
        Remove-Item -LiteralPath $stageDirectory -Recurse -Force
    }
    if (Test-Path -LiteralPath $temporaryArchivePath) {
        Remove-Item -LiteralPath $temporaryArchivePath -Force
    }
}

