@echo off
rem Sammelt die Daten von HKAccess in eine ZIP auf dem Desktop.
rem Diese Datei liegt im Spielordner von Hollow Knight.
cd /d "%~dp0"
echo Daten werden gesammelt ...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0BepInEx\plugins\HKAccess\HKAccess_Daten_sammeln.ps1" -Game "%~dp0."
echo.
pause
