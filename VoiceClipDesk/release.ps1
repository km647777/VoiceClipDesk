param(
    [string]$Version = "",
    [switch]$SkipBuild,
    [switch]$RequireSignature,
    [string]$SignToolPath = $env:SIGNTOOL_PATH,
    [string]$CertificateThumbprint = $env:VOICECLIPDESK_SIGN_CERT_THUMBPRINT,
    [string]$CertificatePfxPath = $env:VOICECLIPDESK_SIGN_PFX,
    [string]$CertificatePfxPassword = $env:VOICECLIPDESK_SIGN_PFX_PASSWORD,
    [string]$TimestampUrl = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"

$project = $PSScriptRoot
$root = Split-Path -Parent $project
$versionFile = Join-Path $project "VERSION"
$buildScript = Join-Path $project "build.ps1"
$exePath = Join-Path $root "VoiceClipDesk.exe"
$readmePath = Join-Path $project "README.md"
$manualPath = Join-Path $project "manual"
$dist = Join-Path $root "dist"

function Assert-Path($path, $message) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw $message
    }
}

function Find-SignTool {
    if (-not [String]::IsNullOrWhiteSpace($SignToolPath)) {
        Assert-Path $SignToolPath "SignToolPath was provided but does not exist: $SignToolPath"
        return $SignToolPath
    }

    $programFilesX86 = ${env:ProgramFiles(x86)}
    if ([String]::IsNullOrWhiteSpace($programFilesX86)) {
        return $null
    }

    $kitBin = Join-Path $programFilesX86 "Windows Kits\10\bin"
    if (-not (Test-Path -LiteralPath $kitBin)) {
        return $null
    }

    $candidate = Get-ChildItem -LiteralPath $kitBin -Filter "signtool.exe" -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '\\x64\\signtool\.exe$' } |
        Sort-Object FullName -Descending |
        Select-Object -First 1

    if ($candidate) {
        return $candidate.FullName
    }
    return $null
}

function Invoke-CodeSigning($target) {
    $hasThumbprint = -not [String]::IsNullOrWhiteSpace($CertificateThumbprint)
    $hasPfx = -not [String]::IsNullOrWhiteSpace($CertificatePfxPath)
    if (-not $hasThumbprint -and -not $hasPfx) {
        return
    }

    $tool = Find-SignTool
    if ([String]::IsNullOrWhiteSpace($tool)) {
        throw "Code signing was requested, but signtool.exe could not be found. Set SIGNTOOL_PATH."
    }

    $args = @("sign", "/fd", "SHA256", "/tr", $TimestampUrl, "/td", "SHA256")
    if ($hasPfx) {
        Assert-Path $CertificatePfxPath "PFX certificate file does not exist: $CertificatePfxPath"
        $args += @("/f", $CertificatePfxPath)
        if (-not [String]::IsNullOrWhiteSpace($CertificatePfxPassword)) {
            $args += @("/p", $CertificatePfxPassword)
        }
    } else {
        $args += @("/sha1", $CertificateThumbprint)
    }
    $args += $target

    & $tool @args
    if ($LASTEXITCODE -ne 0) {
        throw "Code signing failed with exit code $LASTEXITCODE"
    }
}

function Write-Utf8File($path, $content) {
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($path, $content, $utf8NoBom)
}

Assert-Path $versionFile "VERSION file not found: $versionFile"
if ([String]::IsNullOrWhiteSpace($Version)) {
    $Version = (Get-Content -LiteralPath $versionFile -Raw).Trim()
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version must use semantic x.y.z format: $Version"
}

if (-not $SkipBuild) {
    & powershell -ExecutionPolicy Bypass -File $buildScript
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed with exit code $LASTEXITCODE"
    }
}

Assert-Path $exePath "Built executable not found: $exePath"
Assert-Path $readmePath "README not found: $readmePath"
Assert-Path $manualPath "Manual folder not found: $manualPath"

Invoke-CodeSigning $exePath

$signature = Get-AuthenticodeSignature -LiteralPath $exePath
if ($RequireSignature -and $signature.Status -ne "Valid") {
    throw "Release requires a valid signature, but current status is $($signature.Status)."
}

New-Item -ItemType Directory -Force -Path $dist | Out-Null
$packageBase = "VoiceClipDesk-$Version-windows-x64"
$stage = Join-Path $dist "$packageBase-stage"
$packageRoot = Join-Path $stage "VoiceClipDesk"
$zipPath = Join-Path $dist "$packageBase.zip"
$hashPath = Join-Path $dist "$packageBase-SHA256SUMS.txt"
$manifestPath = Join-Path $dist "$packageBase-manifest.json"
$submissionPath = Join-Path $dist "$packageBase-MicrosoftSubmission.txt"

if (Test-Path -LiteralPath $stage) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $packageRoot | Out-Null

Copy-Item -LiteralPath $exePath -Destination (Join-Path $packageRoot "VoiceClipDesk.exe") -Force
Copy-Item -LiteralPath $readmePath -Destination (Join-Path $packageRoot "README.md") -Force
Copy-Item -LiteralPath $manualPath -Destination (Join-Path $packageRoot "manual") -Recurse -Force

if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
Compress-Archive -LiteralPath $packageRoot -DestinationPath $zipPath -Force

$exeHash = Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $packageRoot "VoiceClipDesk.exe")
$zipHash = Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath
$hashLines = @(
    "$($exeHash.Hash)  VoiceClipDesk/VoiceClipDesk.exe",
    "$($zipHash.Hash)  $(Split-Path -Leaf $zipPath)"
)
Write-Utf8File $hashPath (($hashLines -join [Environment]::NewLine) + [Environment]::NewLine)

$manifest = [ordered]@{
    product = "VoiceClipDesk"
    version = $Version
    package = (Split-Path -Leaf $zipPath)
    executable = "VoiceClipDesk.exe"
    publisher = "VoiceClipDesk Contributors"
    signatureStatus = [string]$signature.Status
    signer = if ($signature.SignerCertificate) { $signature.SignerCertificate.Subject } else { "" }
    sha256 = [ordered]@{
        executable = $exeHash.Hash
        package = $zipHash.Hash
    }
    createdAt = (Get-Date).ToString("yyyy-MM-ddTHH:mm:ssK")
    submissionPortal = "https://www.microsoft.com/wdsi/filesubmission"
}
Write-Utf8File $manifestPath (($manifest | ConvertTo-Json -Depth 4) + [Environment]::NewLine)

$submission = @"
VoiceClipDesk $Version - Microsoft Security Intelligence submission notes

Submit as:
- Role: Software developer
- Reason: Incorrectly detected / false positive
- Product: Microsoft Defender SmartScreen if download reputation is the warning, otherwise Microsoft Defender Antivirus

Files to submit:
- Package: $(Split-Path -Leaf $zipPath)
- Executable inside package: VoiceClipDesk/VoiceClipDesk.exe

SHA256:
- Package: $($zipHash.Hash)
- Executable: $($exeHash.Hash)

Publisher/signature:
- Publisher: VoiceClipDesk Contributors
- Authenticode status: $($signature.Status)
- Signer: $(if ($signature.SignerCertificate) { $signature.SignerCertificate.Subject } else { "Unsigned" })

Distribution guidance:
- Publish this exact package after Microsoft returns a clean/not-malware determination.
- Rebuilding changes the hash and may require a new submission.
- Prefer a stable HTTPS URL such as GitHub Releases.
- Show the package SHA256 on the download page.
"@
Write-Utf8File $submissionPath $submission

if (Test-Path -LiteralPath $stage) {
    Remove-Item -LiteralPath $stage -Recurse -Force
}

Write-Host "Release package: $zipPath"
Write-Host "SHA256 sums: $hashPath"
Write-Host "Manifest: $manifestPath"
Write-Host "Microsoft submission notes: $submissionPath"
Write-Host "Signature status: $($signature.Status)"
