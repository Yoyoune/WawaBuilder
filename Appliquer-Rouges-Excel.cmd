@echo off
REM Double-clic : retire du builder ce qui est marque en rouge dans "D:\Dofus 3\WawaBuilder - Panoplies et objets.xlsx"
REM (fermer le fichier dans Excel avant), synchronise, propose de publier, puis regenere l'Excel.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0outils\Appliquer-Rouges.ps1" %*
pause
