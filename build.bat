@echo off
rem HKAccess bauen, ohne SDK: mit dem C#-Compiler, der in jedem Windows steckt (.NET Framework 4).
rem Aufruf:  build.bat                       (Spiel im Standard-Steam-Ordner)
rem          build.bat "D:\Spiele\Hollow Knight"
rem Voraussetzung: BepInEx liegt schon im Spielordner (siehe HKAccess_README.txt).
setlocal
set "HERE=%~dp0"
set "GAME=%~1"
if "%GAME%"=="" set "GAME=C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight"
set "MANAGED=%GAME%\hollow_knight_Data\Managed"
set "BEP=%GAME%\BepInEx\core"
set "OUT=%GAME%\BepInEx\plugins\HKAccess"
set "CSC64=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "CSC32=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%MANAGED%\Assembly-CSharp.dll" (
  echo Spielordner nicht gefunden: %GAME%
  echo Bitte den Spielordner als Parameter angeben, zum Beispiel:
  echo build.bat "D:\Steam\steamapps\common\Hollow Knight"
  goto fehler
)
if not exist "%BEP%\BepInEx.dll" (
  echo BepInEx fehlt im Spielordner. Erst den Inhalt von Spielordner aus der ZIP ins Spiel kopieren.
  goto fehler
)
if not exist "%CSC64%" set "CSC64=%CSC32%"
if not exist "%CSC32%" (
  echo C#-Compiler von Windows nicht gefunden: %CSC32%
  goto fehler
)
if not exist "%OUT%" mkdir "%OUT%"

echo Baue HKAccess.dll ...
"%CSC64%" /nologo /noconfig /nostdlib+ /codepage:65001 /target:library /optimize+ /warn:1 /out:"%OUT%\HKAccess.dll" ^
 /r:"%MANAGED%\mscorlib.dll" /r:"%MANAGED%\System.dll" /r:"%MANAGED%\System.Core.dll" /r:"%MANAGED%\netstandard.dll" ^
 /r:"%MANAGED%\UnityEngine.dll" /r:"%MANAGED%\UnityEngine.CoreModule.dll" /r:"%MANAGED%\UnityEngine.AudioModule.dll" ^
 /r:"%MANAGED%\UnityEngine.Physics2DModule.dll" /r:"%MANAGED%\UnityEngine.UIModule.dll" /r:"%MANAGED%\UnityEngine.UI.dll" ^
 /r:"%MANAGED%\UnityEngine.TextRenderingModule.dll" /r:"%MANAGED%\UnityEngine.InputLegacyModule.dll" /r:"%MANAGED%\UnityEngine.IMGUIModule.dll" /r:"%MANAGED%\UnityEngine.ImageConversionModule.dll" /r:"%MANAGED%\UnityEngine.VideoModule.dll" ^
 /r:"%MANAGED%\Assembly-CSharp.dll" /r:"%MANAGED%\PlayMaker.dll" /r:"%MANAGED%\Unity.TextMeshPro.dll" ^
 /r:"%MANAGED%\TeamCherry.Localization.dll" /r:"%BEP%\BepInEx.dll" /r:"%BEP%\0Harmony.dll" ^
 /recurse:"%HERE%src\Mod\*.cs"
if errorlevel 1 goto fehler

echo Baue HKAccessScene.exe (Szenenbeschreibung) ...
"%CSC64%" /nologo /codepage:65001 /target:exe /platform:anycpu /optimize+ /warn:1 /out:"%OUT%\HKAccessScene.exe" ^
 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
 "%HERE%src\Scene\*.cs"
if errorlevel 1 goto fehler
copy /y "%HERE%dist\catalog.json" "%OUT%\" >nul

echo Baue HKAccessSpeech.exe (32 Bit) ...
"%CSC32%" /nologo /codepage:65001 /target:exe /platform:x86 /optimize+ /out:"%OUT%\HKAccessSpeech.exe" "%HERE%src\SpeechServer\HKAccessSpeech.cs"
if errorlevel 1 goto fehler

if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" (
  echo Baue HKAccessSpeech64.exe (64 Bit, OneCore und Screenreader ueber Prism) ...
  "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:exe /platform:x64 /optimize+ /out:"%OUT%\HKAccessSpeech64.exe" "%HERE%src\SpeechServer64\HKAccessSpeech64.cs"
  if errorlevel 1 goto fehler
)
if exist "%HERE%dist\HKAccessSpeech.exe.config" copy /y "%HERE%dist\*.exe.config" "%OUT%\" >nul 2>nul

copy /y "%HERE%HKAccess_Daten_sammeln.ps1" "%OUT%\" >nul 2>nul
copy /y "%HERE%dist\HKAccess_Raumkarte.txt" "%OUT%\" >nul 2>nul
echo.
echo Fertig. Mod liegt in %OUT%
pause
exit /b 0

:fehler
echo.
echo Bauen fehlgeschlagen.
pause
exit /b 1
