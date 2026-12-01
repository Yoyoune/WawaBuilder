@echo off
REM Double-clic : met a jour WawaBuilder avec les equipements de Jondo, puis propose de publier sur GitHub.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0outils\Synchroniser-Jondo.ps1" %*
pause
