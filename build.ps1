param(
    [string]$OutExe = (Join-Path $PSScriptRoot "dist\NetPet.exe")
)

$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$outDir = Split-Path -Parent $OutExe
if (!(Test-Path $outDir)) {
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
}

$petsOutDir = Join-Path $outDir "pets"
if (!(Test-Path $petsOutDir)) {
    New-Item -ItemType Directory -Force -Path $petsOutDir | Out-Null
}

$assetsPets = Join-Path $PSScriptRoot "assets\pets"
if (Test-Path $assetsPets) {
    Copy-Item -Force -Path (Join-Path $assetsPets "*.png") -Destination $petsOutDir
}

$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = Join-Path $fx "WPF"

$sources = @(
    (Join-Path $PSScriptRoot "src\Program.cs"),
    (Join-Path $PSScriptRoot "src\PetView.cs"),
    (Join-Path $PSScriptRoot "src\MainWindow.cs")
)

$refs = @(
    "$fx\System.dll",
    "$fx\System.Core.dll",
    "$fx\System.Drawing.dll",
    "$fx\System.Net.Http.dll",
    "$fx\System.Web.Extensions.dll",
    "$fx\System.Windows.Forms.dll",
    "$fx\System.Xaml.dll",
    "$wpf\WindowsBase.dll",
    "$wpf\PresentationCore.dll",
    "$wpf\PresentationFramework.dll"
)

$argsList = @("/nologo", "/optimize+", "/target:winexe", "/utf8output", "/out:$OutExe")
foreach ($r in $refs) {
    $argsList += "/reference:$r"
}
$argsList += $sources

Write-Host "Building $OutExe ..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $OutExe"
