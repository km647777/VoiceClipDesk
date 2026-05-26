$ErrorActionPreference = "Stop"

$project = $PSScriptRoot
$root = Split-Path -Parent $project
$build = Join-Path $project "build.ps1"
$release = Join-Path $project "release.ps1"
$versionInfo = Join-Path $project "VersionInfo.cs"
$versionFile = Join-Path $project "VERSION"

function Assert-True($condition, $message) {
    if (-not $condition) {
        throw $message
    }
}

function Assert-Contains($text, $needle, $message) {
    if ($text -notlike "*$needle*") {
        throw $message
    }
}

function Assert-PowerShellParses($path) {
    $tokens = $null
    $errors = $null
    [System.Management.Automation.Language.Parser]::ParseFile($path, [ref]$tokens, [ref]$errors) | Out-Null
    Assert-True ($errors.Count -eq 0) "PowerShell script should parse without errors: $path"
}

Assert-True (Test-Path $versionFile) "VERSION file should exist for stable release naming"
$version = (Get-Content -LiteralPath $versionFile -Raw).Trim()
Assert-True ($version -match '^\d+\.\d+\.\d+$') "VERSION should use semantic x.y.z format"

Assert-True (Test-Path $versionInfo) "VersionInfo.cs should exist"
$versionText = Get-Content -LiteralPath $versionInfo -Raw
Assert-Contains $versionText 'AssemblyProduct("VoiceClipDesk")' "Version info should include product name"
Assert-Contains $versionText 'AssemblyCompany("VoiceClipDesk Contributors")' "Version info should include publisher/company"
Assert-Contains $versionText "AssemblyFileVersion(`"$version.0`")" "Version info should match VERSION"

$buildText = Get-Content -LiteralPath $build -Raw
Assert-PowerShellParses $build
Assert-Contains $buildText 'VoiceClipDesk.exe' "Build output should use stable VoiceClipDesk.exe name"
Assert-Contains $buildText 'VersionInfo.cs' "Build should compile version metadata"
Assert-Contains $buildText 'buildArgs' "Build should assemble compiler arguments so optional release resources can be skipped"
Assert-Contains $buildText 'Skipping application icon' "Build should remain usable from source if AppIcon.ico is not present"

Assert-True (Test-Path $release) "release.ps1 should exist"
$releaseText = Get-Content -LiteralPath $release -Raw
Assert-PowerShellParses $release
Assert-Contains $releaseText 'Get-AuthenticodeSignature' "Release script should verify signing state"
Assert-Contains $releaseText 'Get-FileHash' "Release script should write SHA256 hashes"
Assert-Contains $releaseText 'Microsoft Security Intelligence' "Release script should generate Microsoft submission guidance"
Assert-Contains $releaseText 'VoiceClipDesk-' "Release package should use stable public naming"

Write-Host "Release packaging tests passed"
