$ErrorActionPreference = "Stop"

$compiler = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$source = Join-Path $PSScriptRoot "ManualCapture.cs"
$output = Join-Path $PSScriptRoot "ManualCapture.exe"

if (-not (Test-Path $compiler)) {
    throw "C# compiler not found: $compiler"
}

& $compiler `
    /nologo `
    /target:exe `
    /platform:x64 `
    /codepage:65001 `
    /out:$output `
    /reference:System.Drawing.dll `
    $source

if ($LASTEXITCODE -ne 0) {
    throw "ManualCapture build failed with exit code $LASTEXITCODE"
}

Write-Host "Built $output"
