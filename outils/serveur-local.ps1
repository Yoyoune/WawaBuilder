# Petit serveur web local pour ouvrir WawaBuilder sans GitHub Pages : http://localhost:8131/
# (les fichiers data/*.json ne se chargent pas en ouvrant index.html directement depuis le disque).
param(
    [string]$Racine = (Split-Path -Parent $PSScriptRoot),
    [int]$Port = 8131
)

$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Port/")
$listener.Start()
Write-Host "WawaBuilder servi depuis $Racine sur http://localhost:$Port/  (Ctrl+C pour arrêter)"

$types = @{
    ".html" = "text/html; charset=utf-8"; ".js" = "application/javascript; charset=utf-8"; ".css" = "text/css; charset=utf-8";
    ".json" = "application/json; charset=utf-8"; ".png" = "image/png"; ".jpg" = "image/jpeg"; ".webp" = "image/webp";
    ".svg" = "image/svg+xml"; ".woff2" = "font/woff2"; ".woff" = "font/woff"; ".ico" = "image/x-icon";
    ".docx" = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
}

while ($listener.IsListening) {
    $ctx = $listener.GetContext()
    $res = $ctx.Response
    try {
        $chemin = [System.Uri]::UnescapeDataString($ctx.Request.Url.AbsolutePath)
        if ($chemin -eq "/") { $chemin = "/index.html" }
        $fichier = [System.IO.Path]::GetFullPath((Join-Path $Racine ($chemin.TrimStart("/"))))
        if ($fichier.StartsWith([System.IO.Path]::GetFullPath($Racine)) -and (Test-Path $fichier -PathType Leaf)) {
            $ext = [System.IO.Path]::GetExtension($fichier).ToLowerInvariant()
            $res.ContentType = $(if ($types[$ext]) { $types[$ext] } else { "application/octet-stream" })
            $res.Headers.Add("Cache-Control", "no-cache")
            $octets = [System.IO.File]::ReadAllBytes($fichier)
            $res.ContentLength64 = $octets.Length
            $res.OutputStream.Write($octets, 0, $octets.Length)
        } else {
            $res.StatusCode = 404
        }
    } catch {
        $res.StatusCode = 500
    } finally {
        $res.OutputStream.Close()
    }
}
