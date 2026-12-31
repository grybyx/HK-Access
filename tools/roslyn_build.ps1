param(
  [string]$Managed,
  [string]$Bep,
  [string]$Src,
  [string]$Out
)
$ErrorActionPreference = "Stop"
$asmDir = Split-Path -Parent ([System.Reflection.Assembly]::GetAssembly([psobject]).Location)
Add-Type -Path (Join-Path $PSHOME "Microsoft.CodeAnalysis.dll")
Add-Type -Path (Join-Path $PSHOME "Microsoft.CodeAnalysis.CSharp.dll")
$CS = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]
$popt = New-Object Microsoft.CodeAnalysis.CSharp.CSharpParseOptions([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp5)

function Compile($name, $files, $refs, $kind, $platform, $outPath) {
  $trees = New-Object 'System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]'
  foreach ($f in $files) {
    $text = [System.IO.File]::ReadAllText($f)
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $popt, $f, [System.Text.Encoding]::UTF8))
  }
  $mrefs = New-Object 'System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]'
  foreach ($r in $refs) { $mrefs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($r)) }
  $copt = New-Object Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions($kind)
  $copt = $copt.WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithPlatform($platform).WithWarningLevel(4)
  $comp = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name, $trees, $mrefs, $copt)
  $fs = [System.IO.File]::Create($outPath)
  $res = $comp.Emit($fs)
  $fs.Close()
  $err = 0; $warn = 0
  foreach ($d in $res.Diagnostics) {
    if ($d.Severity -eq [Microsoft.CodeAnalysis.DiagnosticSeverity]::Error) { $err++; Write-Output ("ERR  " + $d.ToString()) }
    elseif ($d.Severity -eq [Microsoft.CodeAnalysis.DiagnosticSeverity]::Warning) {
      $warn++
      if ($d.Id -ne "CS1701" -and $d.Id -ne "CS1702") { Write-Output ("WARN " + $d.ToString()) }
    }
  }
  if (-not $res.Success) { Remove-Item $outPath -ErrorAction SilentlyContinue }
  if (-not $res.Success) { $script:failed = $true }
  Write-Output ("{0}: Erfolg={1} Fehler={2} Warnungen={3}" -f $name, $res.Success, $err, $warn)
}

$m = $Managed
$modRefs = @("mscorlib","System","System.Core","netstandard","UnityEngine","UnityEngine.CoreModule","UnityEngine.AudioModule",
  "UnityEngine.Physics2DModule","UnityEngine.UIModule","UnityEngine.UI","UnityEngine.TextRenderingModule","UnityEngine.InputLegacyModule","UnityEngine.IMGUIModule","UnityEngine.ImageConversionModule","UnityEngine.VideoModule",
  "Assembly-CSharp","PlayMaker","Unity.TextMeshPro","TeamCherry.Localization") | ForEach-Object { Join-Path $m ($_ + ".dll") }
$modRefs += (Join-Path $Bep "BepInEx.dll")
$modRefs += (Join-Path $Bep "0Harmony.dll")
$modFiles = Get-ChildItem -Path (Join-Path $Src "Mod") -Recurse -Filter *.cs | ForEach-Object { $_.FullName }
Compile "HKAccess" $modFiles $modRefs ([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary) ([Microsoft.CodeAnalysis.Platform]::AnyCpu) (Join-Path $Out "HKAccess.dll")

$spRefs = @("mscorlib","System") | ForEach-Object { Join-Path $m ($_ + ".dll") }
Compile "HKAccessSpeech" @((Join-Path $Src "SpeechServer/HKAccessSpeech.cs")) $spRefs ([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication) ([Microsoft.CodeAnalysis.Platform]::X86) (Join-Path $Out "HKAccessSpeech.exe")

# 64-Bit-Sprachserver über Prism (OneCore, Screenreader)
Compile "HKAccessSpeech64" @((Join-Path $Src "SpeechServer64/HKAccessSpeech64.cs")) $spRefs ([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication) ([Microsoft.CodeAnalysis.Platform]::X64) (Join-Path $Out "HKAccessSpeech64.exe")
if ($script:failed) { exit 1 }
