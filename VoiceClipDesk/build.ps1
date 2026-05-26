$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\WPF"
$source = Join-Path $PSScriptRoot "Program.cs"
$versionFile = Join-Path $PSScriptRoot "VERSION"
$versionInfo = Join-Path $PSScriptRoot "VersionInfo.cs"
$icon = Join-Path $PSScriptRoot "AppIcon.ico"
$output = Join-Path $root "VoiceClipDesk.exe"
$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) "VoiceClipDeskBuild"
$tempOutput = Join-Path $tempDir "VoiceClipDesk.exe"

if (-not (Test-Path $compiler)) {
    throw "C# compiler not found: $compiler"
}
if (-not (Test-Path $versionFile)) {
    throw "Version file not found: $versionFile"
}
if (-not (Test-Path $versionInfo)) {
    throw "Version metadata not found: $versionInfo"
}

$version = (Get-Content -LiteralPath $versionFile -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "VERSION must use semantic x.y.z format: $version"
}
$versionInfoText = Get-Content -LiteralPath $versionInfo -Raw
if ($versionInfoText -notlike "*AssemblyFileVersion(`"$version.0`")*") {
    throw "VersionInfo.cs AssemblyFileVersion must match VERSION ($version.0)"
}

New-Item -ItemType Directory -Force -Path $tempDir | Out-Null

$buildArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/codepage:65001",
    "/out:$tempOutput",
    "/reference:$(Join-Path $wpf 'PresentationCore.dll')",
    "/reference:$(Join-Path $wpf 'PresentationFramework.dll')",
    "/reference:$(Join-Path $wpf 'WindowsBase.dll')",
    "/reference:$(Join-Path (Split-Path -Parent $wpf) 'System.Xaml.dll')",
    "/reference:System.Core.dll",
    "/reference:System.Windows.Forms.dll"
)
if (Test-Path -LiteralPath $icon) {
    $buildArgs += "/win32icon:$icon"
} else {
    Write-Warning "Skipping application icon because AppIcon.ico was not found."
}
$buildArgs += @($source, $versionInfo)

& $compiler @buildArgs

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

Copy-Item -LiteralPath $tempOutput -Destination $output -Force
Write-Host "Built $output"
