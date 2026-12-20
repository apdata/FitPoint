<#
.SYNOPSIS
Baut das Installationsprogramm installer\output\FitPoint-<Version>.msi.
.PARAMETER WebView2Setup
Vorhandenes WebView2-Setup von Microsoft. Ohne Angabe wird das kleine Online-Setup geladen.
#>
param([string]$WebView2Setup)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$output = "$PSScriptRoot\output"
$publish = "$output\publish"

function Assert-ExitCode([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step ist fehlgeschlagen (Exitcode $LASTEXITCODE)." }
}

# Reste eines früheren Laufs kämen sonst mit ins Setup.
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
New-Item $output -ItemType Directory -Force | Out-Null

if (-not $WebView2Setup) {
    $WebView2Setup = "$output\MicrosoftEdgeWebview2Setup.exe"
    if (-not (Test-Path $WebView2Setup)) {
        Invoke-WebRequest 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' -OutFile $WebView2Setup -UseBasicParsing
    }
}
$signature = Get-AuthenticodeSignature $WebView2Setup
if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') {
    throw "$WebView2Setup trägt keine gültige Signatur von Microsoft."
}

Push-Location $root
try {
    dotnet tool restore
    Assert-ExitCode 'dotnet tool restore'

    # Self-contained: Die .NET-Runtimes liegen im Programmordner, auf dem Zielrechner ist kein .NET nötig.
    dotnet publish src\FitPoint.Desktop -c Release -r win-x64 --self-contained -o $publish
    Assert-ExitCode 'dotnet publish'

    $version = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
    $msi = "$output\FitPoint-$version.msi"
    dotnet wix build installer\FitPoint.wxs -arch x64 -pdbtype none -o $msi `
        -d "Version=$version" -d "PublishDir=$publish" -d "WebView2Setup=$WebView2Setup" `
        -d "IconFile=$root\src\FitPoint.Desktop\FitPoint.ico"
    Assert-ExitCode 'wix build'
}
finally {
    Pop-Location
}

"Fertig: $msi"
