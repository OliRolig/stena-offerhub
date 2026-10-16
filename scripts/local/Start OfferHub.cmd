@echo off
rem Starts OfferHub from this folder and opens it in the browser. Copied here by scripts/local/publish-local.ps1.
rem Saved quotations are kept in "Gemte tilbud" next to this file. Close the window to stop OfferHub.
setlocal
set "HERE=%~dp0"
set "URL=http://localhost:5180"

rem Already running: just open the browser.
curl.exe -s -o nul "%URL%" && (
    start "" "%URL%"
    exit /b 0
)

rem Development loads the address search token and the user secrets (OpenRouteService key) as with "dotnet watch".
set "ASPNETCORE_ENVIRONMENT=Development"
set "ASPNETCORE_URLS=%URL%"
set "Quotations__Storage=Folder"
set "Quotations__Folder=%HERE%Gemte tilbud"

rem Opens the browser as soon as OfferHub answers.
start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for ($i = 0; $i -lt 60; $i++) { try { Invoke-WebRequest '%URL%' -UseBasicParsing -TimeoutSec 2 | Out-Null; Start-Process '%URL%'; break } catch { Start-Sleep -Seconds 1 } }"

title OfferHub
echo OfferHub koerer paa %URL%
echo Tilbud gemmes i "%HERE%Gemte tilbud"
echo Luk dette vindue for at stoppe OfferHub.
echo.
cd /d "%HERE%app"
OfferHub.Web.exe
