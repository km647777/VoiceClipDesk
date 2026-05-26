$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\WPF"
$program = Join-Path $PSScriptRoot "Program.cs"
$tests = Join-Path $PSScriptRoot "UiSmokeTests.cs"
$output = Join-Path $PSScriptRoot "UiSmokeTests.exe"

& $compiler `
    /nologo `
    /target:exe `
    /platform:x64 `
    /codepage:65001 `
    /main:VoiceClipDesk.UiSmokeTests `
    /out:$output `
    /reference:"$(Join-Path $wpf 'PresentationCore.dll')" `
    /reference:"$(Join-Path $wpf 'PresentationFramework.dll')" `
    /reference:"$(Join-Path $wpf 'WindowsBase.dll')" `
    /reference:"$(Join-Path (Split-Path -Parent $wpf) 'System.Xaml.dll')" `
    /reference:System.Core.dll `
    /reference:System.Windows.Forms.dll `
    $program `
    $tests

if ($LASTEXITCODE -ne 0) {
    throw "Test build failed with exit code $LASTEXITCODE"
}

& $output $root

if ($LASTEXITCODE -ne 0) {
    throw "UI smoke tests failed with exit code $LASTEXITCODE"
}
