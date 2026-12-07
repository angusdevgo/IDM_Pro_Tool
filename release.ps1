<#
.SYNOPSIS
  IDM Pro Tool one-click build, test, and release packaging script.
.DESCRIPTION
  Automates:
    1. Non-interactive build (build.bat --nopause) -> single-file IDM_Pro_Tool.exe
    2. Build and run full regression suite (tests\PatchEngineTests.exe)
    3. Package 3 mandatory Release assets into ../dist/:
         - IDM_Pro_Tool_vX.Y.Z.zip
         - IDM_Pro_Tool.exe.sha256
       and verify IDM_Pro_Tool.exe is ready for upload.
.EXAMPLE
  powershell -NoProfile -ExecutionPolicy Bypass -File .\release.ps1
#>
param(
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$RepoDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$DistDir = Join-Path (Split-Path -Parent $RepoDir) "dist"
Set-Location $RepoDir

# Extract AppVersion from src/PatchEngine.cs
$patchSrc = Get-Content -Raw -Encoding UTF8 (Join-Path $RepoDir "src\PatchEngine.cs")
if ($patchSrc -notmatch 'AppVersion\s*=\s*"([^"]+)"') {
    throw "Could not parse AppVersion from src\PatchEngine.cs"
}
$ver = $Matches[1]
Write-Host "=== IDM Pro Tool Release Pipeline (v$ver) ===" -ForegroundColor Cyan

# 1. Build main executable (non-interactive)
Write-Host "[1/4] Building IDM_Pro_Tool.exe..." -ForegroundColor Yellow
& cmd.exe /c "build.bat --nopause"
if ($LASTEXITCODE -ne 0) { throw "Main build failed (exit $LASTEXITCODE)" }

# 2. Build & run regression tests
if (-not $SkipTests) {
    Write-Host "[2/4] Building & running regression tests..." -ForegroundColor Yellow
    & cmd.exe /c "tests\build_tests.bat"
    if ($LASTEXITCODE -ne 0) { throw "Test build failed (exit $LASTEXITCODE)" }
    & (Join-Path $RepoDir "tests\PatchEngineTests.exe")
    if ($LASTEXITCODE -ne 0) { throw "Regression tests failed (exit $LASTEXITCODE)" }
} else {
    Write-Host "[2/4] Skipping regression tests (-SkipTests)" -ForegroundColor DarkYellow
}

# 3. Compute SHA-256 sidecar & build zip package
Write-Host "[3/4] Generating release artifacts..." -ForegroundColor Yellow
if (-not (Test-Path $DistDir)) { New-Item -ItemType Directory -Path $DistDir | Out-Null }

$exePath = Join-Path $RepoDir "IDM_Pro_Tool.exe"
$sha = (Get-FileHash -Algorithm SHA256 -Path $exePath).Hash.ToUpperInvariant()
$shaFile = Join-Path $DistDir "IDM_Pro_Tool.exe.sha256"
[System.IO.File]::WriteAllText($shaFile, "$sha  IDM_Pro_Tool.exe`r`n", (New-Object System.Text.UTF8Encoding($false)))

$zipPath = Join-Path $DistDir "IDM_Pro_Tool_v$ver.zip"
if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
Compress-Archive -Path $exePath, (Join-Path $RepoDir "README.md"), (Join-Path $RepoDir "README.zh.md"), (Join-Path $RepoDir "LICENSE") -DestinationPath $zipPath

# 4. Verify all 3 release assets
Write-Host "[4/4] Verifying release triad..." -ForegroundColor Yellow
$exeInfo = Get-Item $exePath
$zipInfo = Get-Item $zipPath
$shaInfo = Get-Item $shaFile
Write-Host ("  1. {0} ({1:N0} B)" -f $zipInfo.FullName, $zipInfo.Length) -ForegroundColor Green
Write-Host ("  2. {0} ({1:N0} B)" -f $exeInfo.FullName, $exeInfo.Length) -ForegroundColor Green
Write-Host ("  3. {0} ({1:N0} B) -> {2}" -f $shaInfo.FullName, $shaInfo.Length, $sha) -ForegroundColor Green
Write-Host "=== Release v$ver artifacts ready! ===" -ForegroundColor Cyan
