$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

foreach ($dossier in "resultats", "resultats-gauche") {
    if (-not (Test-Path $dossier)) { throw "Dossier « $dossier » introuvable : sans lui, l'application installée serait muette." }
}

Write-Host "1/3  Compilation..."
if (Test-Path publication) { Remove-Item publication -Recurse -Force }
dotnet publish src\Accordeon_Project.App -c Release -p:Platform=x64 -r win-x64 --self-contained true -o publication
if ($LASTEXITCODE -ne 0) { throw "La compilation a échoué." }

Write-Host "2/3  Copie de vos enregistrements..."
Copy-Item resultats, resultats-gauche -Destination publication -Recurse

Write-Host "3/3  Création de l'installateur..."
$iscc = Get-ChildItem "${env:ProgramFiles(x86)}\Inno Setup*\ISCC.exe", "$env:ProgramFiles\Inno Setup*\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup*\ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup introuvable. Installez-le : winget install JRSoftware.InnoSetup" }
& $iscc.FullName installateur.iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup a échoué." }

Write-Host "Terminé : $PSScriptRoot\installateur\Accordeo-Installation.exe"
