<#
.SYNOPSIS
Publishes OfferHub to a local folder with a launcher, so it can be started without VS Code or the .NET CLI.

.DESCRIPTION
Creates this layout in the destination folder:
  Start OfferHub.cmd   starts OfferHub and opens it in the browser
  Vejledning.txt       short Danish guide for testers
  app\                 the published web app (replaced on every publish)
  Gemte tilbud\        saved quotations as JSON files (never touched by this script)

Run it again after pulling changes to update the app. Without -SelfContained the .NET 10 runtime must be
installed; with it, the runtime is bundled (larger, but runs on any 64-bit Windows).

With -ZipPath the folder is also packed into a zip for testers. The zip is always self-contained and never
includes saved quotations.

.PARAMETER OpenRouteServiceApiKey
Optional key written into the published app, so real driving distances work on machines without your user
secrets. Anyone with the folder or zip can read it: use a separate key for testers and revoke it afterwards.

.EXAMPLE
./scripts/local/publish-local.ps1 -Destination "$HOME\Desktop\BPR\Tilbud"

.EXAMPLE
./scripts/local/publish-local.ps1 -Destination "$HOME\Desktop\OfferHub test" -ZipPath "$HOME\Desktop\OfferHub.zip"
#>
param(
    [Parameter(Mandatory = $true)]
    [string] $Destination,

    [switch] $SelfContained,

    [string] $ZipPath,

    [string] $OpenRouteServiceApiKey
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$destinationRoot = [System.IO.Path]::GetFullPath($Destination)
$appFolder = Join-Path $destinationRoot 'app'
$quotationFolder = Join-Path $destinationRoot 'Gemte tilbud'

# Testers do not have .NET installed.
if ($ZipPath) {
    $SelfContained = $true
}

# A running app locks its files, and the publish would fail halfway.
$running = Get-Process -Name 'OfferHub.Web' -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path.StartsWith($appFolder, [System.StringComparison]::OrdinalIgnoreCase) }
if ($running) {
    throw 'OfferHub is running from this folder. Close the OfferHub window, then publish again.'
}

# Leftover runtime files from an earlier self-contained publish would confuse a framework-dependent one.
if (Test-Path -LiteralPath $appFolder) {
    Remove-Item -LiteralPath $appFolder -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $destinationRoot, $quotationFolder | Out-Null

$publishArguments = @(
    'publish', (Join-Path $repositoryRoot 'src\OfferHub.Web\OfferHub.Web.csproj'),
    '--configuration', 'Release',
    '--output', $appFolder
)
if ($SelfContained) {
    $publishArguments += @('--runtime', 'win-x64', '--self-contained', 'true')
}

dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

if ($OpenRouteServiceApiKey) {
    # The launcher runs in Development; user secrets, where present, still take precedence over this file.
    $settingsPath = Join-Path $appFolder 'appsettings.Development.json'
    $settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    $settings | Add-Member -NotePropertyName 'OpenRouteService' -NotePropertyValue ([pscustomobject] @{ ApiKey = $OpenRouteServiceApiKey }) -Force
    $settings | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $settingsPath -Encoding UTF8
}

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Start OfferHub.cmd') -Destination $destinationRoot -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Vejledning.txt') -Destination $destinationRoot -Force

Write-Host "OfferHub is published to $destinationRoot. Start it with 'Start OfferHub.cmd'."

if ($ZipPath) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

    $zipFile = [System.IO.Path]::GetFullPath($ZipPath)
    if (Test-Path -LiteralPath $zipFile) {
        Remove-Item -LiteralPath $zipFile -Force
    }

    # Built entry by entry so the developer's saved quotations stay out; the folder itself goes in empty.
    $zip = [System.IO.Compression.ZipFile]::Open($zipFile, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = @(
            Get-Item -LiteralPath (Join-Path $destinationRoot 'Start OfferHub.cmd'), (Join-Path $destinationRoot 'Vejledning.txt')
        ) + @(Get-ChildItem -LiteralPath $appFolder -Recurse -File)

        foreach ($file in $files) {
            $entryName = 'OfferHub/' + $file.FullName.Substring($destinationRoot.Length).TrimStart('\').Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, $file.FullName, $entryName, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
        $zip.CreateEntry('OfferHub/Gemte tilbud/') | Out-Null
    }
    finally {
        $zip.Dispose()
    }

    $sizeInMegabytes = [math]::Round((Get-Item -LiteralPath $zipFile).Length / 1MB)
    Write-Host "Zip for testers: $zipFile ($sizeInMegabytes MB)."
}
