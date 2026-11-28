<#
  Builds a release of Siamak:
    artifacts/publish/Siamak.exe                 self-contained single file (no .NET install needed)
    artifacts/Siamak-<version>-portable.zip      the same exe, zipped
    artifacts/installer/Siamak-Setup-<version>.exe   per-user installer (needs Inno Setup 6)
    artifacts/SHA256SUMS.txt                     hashes to check the downloads

  Usage:  powershell -ExecutionPolicy Bypass -File build\publish.ps1 [-Version 1.0.0]
#>
param([string]$Version = "1.0.0")
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$artifacts = Join-Path $root "artifacts"
$publish = Join-Path $artifacts "publish"
if (Test-Path $artifacts) { Remove-Item $artifacts -Recurse -Force }

Write-Host "Testing..."
& dotnet test (Join-Path $root "Siamak.sln") -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "tests failed" }

Write-Host "Publishing $Version..."
& dotnet publish (Join-Path $root "src\Siamak.App\Siamak.App.csproj") -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishReadyToRun=true -p:DebugType=none -p:Version=$Version -o $publish --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

$zip = Join-Path $artifacts "Siamak-$Version-portable.zip"
Compress-Archive -Path (Join-Path $publish "Siamak.exe"), (Join-Path $root "README.md"), (Join-Path $root "CHANGELOG.md"), (Join-Path $root "LICENSE") -DestinationPath $zip

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    Write-Host "Building the installer..."
    & $iscc "/DAppVersion=$Version" "/Q" (Join-Path $root "installer\siamak.iss")
    if ($LASTEXITCODE -ne 0) { throw "installer failed" }
} else {
    Write-Warning "Inno Setup 6 not found: skipping the installer."
}

$files = @(Join-Path $publish "Siamak.exe"; $zip) + @(Get-ChildItem (Join-Path $artifacts "installer") -Filter *.exe -ErrorAction SilentlyContinue | ForEach-Object FullName)
$sums = $files | ForEach-Object { "{0}  {1}" -f (Get-FileHash $_ -Algorithm SHA256).Hash.ToLowerInvariant(), (Split-Path $_ -Leaf) }
$sums | Set-Content (Join-Path $artifacts "SHA256SUMS.txt") -Encoding ascii
Write-Host ""
$sums | ForEach-Object { Write-Host $_ }
$files | ForEach-Object { "{0,-34} {1,8:N1} MB" -f (Split-Path $_ -Leaf), ((Get-Item $_).Length / 1MB) } | Write-Host
