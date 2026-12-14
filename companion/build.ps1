$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $scriptDir
$outExe = Join-Path $repoRoot "KawaiiDeskBuddiesCompanion.exe"

$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fxDir "csc.exe"
$wpfDir = Join-Path $fxDir "WPF"

if (-not (Test-Path $csc)) {
    throw "No se encontro csc.exe en $csc"
}

$sources = @(
    (Join-Path $scriptDir "Win32Interop.cs"),
    (Join-Path $scriptDir "CompanionConfig.cs"),
    (Join-Path $scriptDir "BuddyTracker.cs"),
    (Join-Path $scriptDir "KawaiiArt.cs"),
    (Join-Path $scriptDir "EffectsWindow.cs"),
    (Join-Path $scriptDir "BoxWindow.cs"),
    (Join-Path $scriptDir "Program.cs")
)

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/codepage:65001",
    "/utf8output",
    "/out:$outExe",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\WindowsBase.dll",
    "/r:$fxDir\System.Xaml.dll",
    "/r:$fxDir\System.Drawing.dll",
    "/r:$fxDir\System.Windows.Forms.dll"
) + $sources

Write-Host "Compilando KawaiiDeskBuddiesCompanion.exe..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Error al compilar (codigo $LASTEXITCODE)"
}

$info = Get-Item $outExe
Write-Host ("Compilacion exitosa: {0} ({1:N1} KB)" -f $info.FullName, ($info.Length / 1KB))
