<#
.SYNOPSIS
    Builds a self-contained WinAdmin package that can be copied to any machine without dependencies.

.DESCRIPTION
    1. Builds the React frontend (npm run build -> src/backend/WinAdmin.Api/wwwroot).
    2. Publishes the backend as a self-contained app; the .NET runtime is included in the package.
    3. Result: releases/dist/ is ready to copy. Node.js and .NET are not required on the target machine.

.PARAMETER OutputPath
    Where to place the finished package. Default: releases/dist/ inside the project.

.PARAMETER Runtime
    Platform RID. Default: win-x64. For 32-bit: win-x86.

.EXAMPLE
    .\releases\build.ps1
    .\releases\build.ps1 -OutputPath "C:\Builds\WinAdmin-1.0"
#>
[CmdletBinding()]
param(
    [string]$OutputPath = "$PSScriptRoot\dist",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$Root = Resolve-Path "$PSScriptRoot\.."

function Step($msg) { Write-Host "`n==> $msg" -ForegroundColor Cyan }
function Ok($msg)   { Write-Host "    $msg" -ForegroundColor Green }

# 1. Frontend
Step "Building frontend (npm run build)"
Push-Location "$Root\src\frontend"
try {
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "npm run build failed." }
    Ok "Static assets -> src/backend/WinAdmin.Api/wwwroot"
} finally {
    Pop-Location
}

# 2. Backend (self-contained)
Step "Publishing self-contained backend ($Runtime)"
dotnet publish "$Root\src\backend\WinAdmin.Api\WinAdmin.Api.csproj" `
    --configuration Release `
    --runtime $Runtime `
    --self-contained true `
    --output $OutputPath `
    /p:PublishSingleFile=false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }
Ok "Package -> $OutputPath"

# 3. Documentation and installation scripts
Step "Copying package documentation"
$PackageDir = "$PSScriptRoot\package"
if (Test-Path $PackageDir) {
    Copy-Item "$PackageDir\*" $OutputPath -Recurse -Force
    Copy-Item "$PSScriptRoot\install-service.ps1" $OutputPath -Force
    Copy-Item "$PSScriptRoot\download-release.ps1" $OutputPath -Force
    Copy-Item "$PSScriptRoot\update-release.ps1" $OutputPath -Force
    Copy-Item "$PSScriptRoot\install-from-github.ps1" $OutputPath -Force
    Ok "README, docs, scripts -> $OutputPath"
}

# 4. Summary
$SizeMb = [math]::Round((Get-ChildItem $OutputPath -Recurse | Measure-Object Length -Sum).Sum / 1MB)
Write-Host "`nDone. Package size: ~$SizeMb MB" -ForegroundColor Green
Write-Host @"

Copy to the target machine:
  1. Copy the '$OutputPath' folder to the target machine
  2. Run without IIS (zero dependencies):
       .\WinAdmin.exe --urls http://localhost:8080
  3. Run as a Windows Service:
       .\install-service.ps1 -Port 8080
  4. Under IIS: install ASP.NET Core Hosting Bundle (~25 MB), then run releases\install.ps1
"@ -ForegroundColor Yellow
