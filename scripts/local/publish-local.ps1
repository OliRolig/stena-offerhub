<#
.SYNOPSIS
Publishes OfferHub to a local folder with a launcher, so it can be started without VS Code or the .NET CLI.

.DESCRIPTION
Creates this layout in the destination folder:
  Start OfferHub.cmd   starts OfferHub and opens it in the browser
  app\                 the published web app (replaced on every publish)
  Gemte tilbud\        saved quotations as JSON files (never touched by this script)

Run it again after pulling changes to update the app. The .NET 10 runtime must be installed.

.EXAMPLE
./scripts/local/publish-local.ps1 -Destination "$HOME\Desktop\BPR\Tilbud"
#>
param(
    [Parameter(Mandatory = $true)]
    [string] $Destination
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$destinationRoot = [System.IO.Path]::GetFullPath($Destination)
$appFolder = Join-Path $destinationRoot 'app'
$quotationFolder = Join-Path $destinationRoot 'Gemte tilbud'

# A running app locks its files, and the publish would fail halfway.
$running = Get-Process -Name 'OfferHub.Web' -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -and $_.Path.StartsWith($appFolder, [System.StringComparison]::OrdinalIgnoreCase) }
if ($running) {
    throw 'OfferHub is running from this folder. Close the OfferHub window, then publish again.'
}

New-Item -ItemType Directory -Force -Path $destinationRoot, $quotationFolder | Out-Null

dotnet publish (Join-Path $repositoryRoot 'src\OfferHub.Web\OfferHub.Web.csproj') --configuration Release --output $appFolder
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Start OfferHub.cmd') -Destination $destinationRoot -Force

Write-Host "OfferHub is published to $destinationRoot. Start it with 'Start OfferHub.cmd'."
