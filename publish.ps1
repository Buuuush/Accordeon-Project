# Publie l'application en Release puis compile l'installateur Inno Setup 6.
# Usage : .\publish.ps1
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

Write-Host "1/3  Publication Release..."
if (Test-Path publish) { Remove-Item publish -Recurse -Force }
dotnet publish src\Accordeon_Project.App -c Release -o publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish a échoué." }

# L'application a besoin de ses enregistrements sonores pour ne pas être muette.
foreach ($dossier in "resultats", "resultats-gauche") {
    if (Test-Path $dossier) {
        Copy-Item $dossier -Destination publish -Recurse -Force
    } else {
        Write-Warning "Dossier « $dossier » introuvable : l'application installée pourrait être muette."
    }
}

Write-Host "2/3  Recherche d'Inno Setup 6 (ISCC.exe)..."
$iscc = Get-ChildItem "${env:ProgramFiles(x86)}\Inno Setup*\ISCC.exe", "$env:ProgramFiles\Inno Setup*\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1

if (-not $iscc) {
    Write-Host ""
    Write-Host "3/3  Inno Setup 6 introuvable : l'installateur n'a pas été compilé."
    Write-Host "      La publication est prête dans « publish\ »."
    Write-Host "      Installez Inno Setup 6 puis relancez ce script :"
    Write-Host "        winget install JRSoftware.InnoSetup"
    exit 0
}

Write-Host "3/3  Compilation de l'installateur (installer\Accordeon-Setup.iss)..."
& $iscc.FullName installer\Accordeon-Setup.iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup a échoué." }

Write-Host "Terminé : $PSScriptRoot\installer\Output\Accordeon-Setup.exe"