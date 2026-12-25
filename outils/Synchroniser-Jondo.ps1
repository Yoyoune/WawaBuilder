# Synchronise WawaBuilder avec les équipements et les sorts de Jondo (lecture seule sur Jondo et le client).
#   - compile l'outil WawaSync s'il ne l'est pas encore (ou si son code a changé) ;
#   - régénère data\items.json, data\sets.json et les icônes icons\<iconId>.png, puis les sorts des classes et
#     les sorts communs : data\spells.json, data\lignees.json (les deux lignées de chaque classe), icons\spells et icons\lignees ;
#   - montre ce qui a changé, puis propose de publier sur GitHub (commit + push).
# Peut tourner pendant que le serveur Jondo ou le jeu sont lancés.
param(
    [switch]$SansIcones,
    [switch]$Publier,
    [string]$Jondo = "D:\Dofus 3\JondoEmu-main\JondoEmu-main",
    [string]$Client = "D:\Dofus 3\Client 3.6.10.11",
    [string]$Ajouts = "D:\Dofus 3\WakfuImports\contenu"
)
# "Continue" : sous PowerShell 5.1, ce que git/dotnet écrivent sur stderr (progression du push...) deviendrait
# une erreur fatale en mode "Stop" ; les échecs sont testés avec $LASTEXITCODE.
$ErrorActionPreference = "Continue"
$racine = Split-Path -Parent $PSScriptRoot
$outil = Join-Path $PSScriptRoot "WawaSync"
$exe = Join-Path $outil "bin\WawaSync.exe"

# compile si besoin (exe absent ou plus ancien qu'un fichier source)
$sources = Get-ChildItem $outil -File | Where-Object { $_.Extension -in ".cs", ".csproj" }
$aCompiler = -not (Test-Path $exe)
if (-not $aCompiler) {
    $dateExe = (Get-Item $exe).LastWriteTime
    $aCompiler = [bool]($sources | Where-Object { $_.LastWriteTime -gt $dateExe })
}
if ($aCompiler) {
    Write-Host "Compilation de WawaSync..." -ForegroundColor Cyan
    & dotnet build (Join-Path $outil "WawaSync.csproj") -c Release -o (Join-Path $outil "bin") --nologo -v q
    if ($LASTEXITCODE -ne 0) { Write-Host "La compilation de WawaSync a échoué (il faut le SDK .NET 10)." -ForegroundColor Red; exit 1 }
}

$arguments = @("--sortie", $racine, "--jondo", $Jondo, "--client", $Client, "--ajouts", $Ajouts, "--court")
if ($SansIcones) { $arguments += "--sans-icones" }
& $exe @arguments
if ($LASTEXITCODE -ne 0) { Write-Host "WawaSync a échoué (code $LASTEXITCODE)." -ForegroundColor Red; exit 1 }

# ce qui a changé par rapport à la version publiée
Push-Location $racine
try {
    if (-not (Test-Path (Join-Path $racine ".git"))) { Write-Host "Pas de dépôt git ici : rien à publier."; return }
    $changements = git status --porcelain -- data icons outils/WawaSync/exclusions.json
    if (-not $changements) {
        Write-Host "`nAucun changement : WawaBuilder est déjà à jour avec Jondo." -ForegroundColor Green
        return
    }
    $nb = @($changements).Count
    Write-Host "`n$nb fichier(s) modifié(s) dans data\ et icons\ :" -ForegroundColor Yellow
    $changements | Select-Object -First 15 | ForEach-Object { Write-Host "  $_" }
    if ($nb -gt 15) { Write-Host "  ..." }

    if (-not $Publier) {
        $reponse = Read-Host "`nPublier ces changements sur GitHub maintenant ? (O/N)"
        $Publier = $reponse -match '^[oOyY]'
    }
    if ($Publier) {
        git add -A -- data icons outils/WawaSync/exclusions.json
        git commit -m "Synchro Jondo du $(Get-Date -Format 'yyyy-MM-dd HH:mm')" | Out-Null
        git push
        if ($LASTEXITCODE -eq 0) { Write-Host "Publié. GitHub Pages met à jour le site en 1 à 2 minutes." -ForegroundColor Green }
        else { Write-Host "Le push a échoué (connexion GitHub ?). Le commit est fait en local : relancer 'git push' plus tard." -ForegroundColor Red }
    } else {
        Write-Host "Non publié. Pour voir le résultat en local : outils\serveur-local.ps1 puis http://localhost:8131/"
    }
} finally { Pop-Location }
