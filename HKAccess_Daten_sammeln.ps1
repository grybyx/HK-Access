# Packt Protokolle, Einstellungen und Logs von HKAccess in eine ZIP auf dem Desktop.
# Der Name enthält Datum und Uhrzeit, damit nie versehentlich eine alte ZIP verschickt wird.
param([string]$Game = "")
if ($Game -eq "") { $Game = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) }
$mod = Join-Path $Game "BepInEx\plugins\HKAccess"
$stamp = Get-Date -Format "yyyy-MM-dd_HH-mm"
$desk = [Environment]::GetFolderPath("Desktop")
$zip = Join-Path $desk ("HKAccess_Daten_" + $stamp + ".zip")
$tmp = Join-Path $env:TEMP ("hkaccess_" + $stamp)
New-Item -ItemType Directory -Force -Path $tmp | Out-Null

$files = @(
  (Join-Path $Game "BepInEx\LogOutput.log"),
  (Join-Path $Game "BepInEx\config\HKAccess.cfg"),
  (Join-Path $mod "HKAccess.log"),
  (Join-Path $mod "HKAccess_vorher.log"),
  (Join-Path $mod "HKAccessSpeech.log"),
  (Join-Path $mod "HKAccessSpeech64.log"),
  (Join-Path $mod "HKAccess_szenenbild.log"),
  (Join-Path $mod "HKAccessVoices.txt"),
  (Join-Path $mod "HKAccessVoices64.txt"),
  (Join-Path $env:USERPROFILE "AppData\LocalLow\Team Cherry\Hollow Knight\Player.log"),
  (Join-Path $env:USERPROFILE "AppData\LocalLow\Team Cherry\Hollow Knight\Player-prev.log")
)
foreach ($f in $files) { if (Test-Path $f) { Copy-Item $f $tmp -Force } }
Get-ChildItem -Path $mod -Filter "besucht_*.txt" -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName $tmp -Force }
# Ausweichordner, falls der Spielordner schreibgeschützt war
$alt = Join-Path $env:LOCALAPPDATA "HKAccess"
if (Test-Path $alt) { Copy-Item $alt (Join-Path $tmp "LocalAppData_HKAccess") -Recurse -Force -ErrorAction SilentlyContinue }
# Protokolle der Szenenbeschreibung (gemeinsamer Ordner aller Mods; nur Protokolle, keine Modelle)
$sceneRoot = Join-Path $env:LOCALAPPDATA "Grybyx\SceneAI"
if (Test-Path $sceneRoot) {
  $sceneDst = Join-Path $tmp "SceneAI"
  New-Item -ItemType Directory -Force -Path $sceneDst | Out-Null
  Get-ChildItem -Path $sceneRoot -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Length -lt 2MB -and ($_.Extension -eq ".log" -or $_.Extension -eq ".json") } | Copy-Item -Destination $sceneDst -Force -ErrorAction SilentlyContinue
}
# Absturzberichte: Unity-Absturzordner in %TEMP% (nur Text und Protokolle, keine großen Speicherabbilder),
# Windows-Fehlerberichte zu hollow_knight.exe
$crashDst = Join-Path $tmp "Abstuerze"
$crashRoots = @((Join-Path $env:TEMP "Team Cherry\Hollow Knight\Crashes"), (Join-Path $env:LOCALAPPDATA "Temp\Team Cherry\Hollow Knight\Crashes"))
foreach ($root in $crashRoots) {
  if (Test-Path $root) {
    Get-ChildItem -Path $root -Directory -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 3 | ForEach-Object {
      $d = Join-Path $crashDst $_.Name
      New-Item -ItemType Directory -Force -Path $d | Out-Null
      Get-ChildItem -Path $_.FullName -File -ErrorAction SilentlyContinue | Where-Object { $_.Extension -ne ".dmp" -or $_.Length -lt 5MB } | Copy-Item -Destination $d -Force -ErrorAction SilentlyContinue
    }
  }
}
$wer = Join-Path $env:ProgramData "Microsoft\Windows\WER\ReportArchive"
if (Test-Path $wer) {
  Get-ChildItem -Path $wer -Directory -Filter "AppCrash_hollow_knight*" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 3 | ForEach-Object {
    $d = Join-Path $crashDst ("WER_" + $_.Name)
    New-Item -ItemType Directory -Force -Path $d | Out-Null
    Get-ChildItem -Path $_.FullName -Filter "*.wer" -ErrorAction SilentlyContinue | Copy-Item -Destination $d -Force -ErrorAction SilentlyContinue
  }
}
$proto = Join-Path $mod "Protokolle"
if (Test-Path $proto) { Copy-Item $proto (Join-Path $tmp "Protokolle") -Recurse -Force }

Compress-Archive -Path (Join-Path $tmp "*") -DestinationPath $zip -Force
Remove-Item $tmp -Recurse -Force

$log = Join-Path $mod "HKAccess.log"
if (Test-Path $log) {
  $first = Get-Content $log -TotalCount 1 -Encoding UTF8
  Write-Host ("Letztes Mod-Protokoll vom " + (Get-Item $log).LastWriteTime.ToString("dd.MM.yyyy HH:mm") + ". Erste Zeile: " + $first)
} else {
  Write-Host "Kein Mod-Protokoll gefunden. Lief das Spiel mit dem Mod?"
}
Write-Host ("Gespeichert auf dem Desktop: " + (Split-Path -Leaf $zip))
