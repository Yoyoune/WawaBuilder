# Retire du builder tout ce qui est marqué en rouge (fond ou texte) dans l'Excel des panoplies et objets :
#   1. met de côté le fichier annoté dans D:\Dofus 3\Sauvegardes ;
#   2. ajoute les panoplies (avec leurs pièces) et objets rouges à outils\WawaSync\exclusions.json ;
#   3. lance la synchro Jondo (qui propose ensuite de publier sur GitHub) ;
#   4. régénère l'Excel à jour (sans les objets retirés).
param([string]$Excel = "D:\Dofus 3\WawaBuilder - Panoplies et objets.xlsx")
$ErrorActionPreference = "Continue"
$racine = Split-Path -Parent $PSScriptRoot
$outil = Join-Path $PSScriptRoot "ListesExcel"
$exe = Join-Path $outil "bin\ListesExcel.exe"

if (-not (Test-Path $Excel)) { Write-Host "Fichier introuvable : $Excel" -ForegroundColor Red; exit 1 }
$sources = Get-ChildItem $outil -File | Where-Object { $_.Extension -in ".cs", ".csproj" }
if (-not (Test-Path $exe) -or ($sources | Where-Object { $_.LastWriteTime -gt (Get-Item $exe).LastWriteTime })) {
    Write-Host "Compilation de ListesExcel..." -ForegroundColor Cyan
    & dotnet build (Join-Path $outil "ListesExcel.csproj") -c Release -o (Join-Path $outil "bin") --nologo -v q
    if ($LASTEXITCODE -ne 0) { Write-Host "La compilation a échoué (il faut le SDK .NET 10)." -ForegroundColor Red; exit 1 }
}

# 1. trace du fichier annoté
$sauvegardes = "D:\Dofus 3\Sauvegardes"
New-Item -ItemType Directory -Force $sauvegardes | Out-Null
$copie = Join-Path $sauvegardes ("{0} - marques rouges du {1}.xlsx" -f [IO.Path]::GetFileNameWithoutExtension($Excel), (Get-Date -Format "yyyy-MM-dd HH'h'mm"))
Copy-Item $Excel $copie
Write-Host "Fichier annoté gardé : $copie"

# 2. rouge -> exclusions.json
& $exe --rouges $Excel --appliquer
if ($LASTEXITCODE -ne 0) { Write-Host "Lecture des marques rouges impossible." -ForegroundColor Red; exit 1 }
$reponse = Read-Host "`nVérifie la liste « À vérifier » ci-dessus s'il y en a une. Continuer avec la synchro ? (O/N)"
if ($reponse -notmatch '^[oOyY]') { Write-Host "Arrêté : exclusions.json est à jour, la synchro n'a pas été faite."; exit 0 }

# 3. synchro (+ proposition de publier)
& (Join-Path $PSScriptRoot "Synchroniser-Jondo.ps1")

# 4. Excel à jour
& $exe --sortie $Excel
if ($LASTEXITCODE -eq 0) { Write-Host "Excel régénéré : $Excel" -ForegroundColor Green }
else { Write-Host "Excel non régénéré (fichier ouvert dans Excel ?). Relancer : outils\ListesExcel\bin\ListesExcel.exe" -ForegroundColor Yellow }
