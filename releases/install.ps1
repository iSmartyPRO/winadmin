<#
.SYNOPSIS
    Publishes and installs WinAdmin as an IIS site/application.

.DESCRIPTION
    1. Publishes the application (dotnet publish) to the target directory.
    2. Creates an application pool that runs under the specified service account
       (administrator rights are required for service and power management).
    3. Creates an IIS site on the specified port.
    4. Prepares the SQLite data directory (database and audit).

    Requires administrator rights and the ASP.NET Core Hosting Bundle.

.EXAMPLE
    .\install.ps1 -SiteName "WinAdmin" -Port 8080 `
        -PhysicalPath "C:\inetpub\WinAdmin" `
        -ServiceAccount "DOMAIN\svc-WinAdmin" -ServicePassword (Read-Host -AsSecureString)
#>
[CmdletBinding()]
param(
    [string]$SiteName = "WinAdmin",
    [int]$Port = 8080,
    [string]$PhysicalPath = "C:\inetpub\WinAdmin",
    [string]$DataPath = "C:\ProgramData\WinAdmin",
    [string]$ProjectPath = "$PSScriptRoot\..\src\backend\WinAdmin.Api\WinAdmin.Api.csproj",

    [Parameter(Mandatory = $true)][string]$ServiceAccount,
    [Parameter(Mandatory = $true)][securestring]$ServicePassword
)

$ErrorActionPreference = "Stop"

Write-Host "==> Checking administrator rights" -ForegroundColor Cyan
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Run this script as Administrator."
}

Import-Module WebAdministration

Write-Host "==> Publishing application to $PhysicalPath" -ForegroundColor Cyan
dotnet publish $ProjectPath -c Release -o $PhysicalPath
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

Write-Host "==> Data directory $DataPath" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $DataPath | Out-Null
# Grant the service account access to the data directory.
icacls $DataPath /grant "${ServiceAccount}:(OI)(CI)F" | Out-Null

$plainPwd = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($ServicePassword))

Write-Host "==> Application pool $SiteName" -ForegroundColor Cyan
if (Test-Path "IIS:\AppPools\$SiteName") { Remove-WebAppPool -Name $SiteName }
New-WebAppPool -Name $SiteName | Out-Null
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name managedRuntimeVersion -Value ""   # No Managed Code
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name processModel.identityType -Value SpecificUser
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name processModel.userName -Value $ServiceAccount
Set-ItemProperty "IIS:\AppPools\$SiteName" -Name processModel.password -Value $plainPwd

Write-Host "==> IIS site $SiteName on port $Port" -ForegroundColor Cyan
if (Test-Path "IIS:\Sites\$SiteName") { Remove-Website -Name $SiteName }
New-Website -Name $SiteName -Port $Port -PhysicalPath $PhysicalPath -ApplicationPool $SiteName | Out-Null

Write-Host "==> Configuring database path (WinAdmin__DatabasePath)" -ForegroundColor Cyan
$env:WinAdmin__DatabasePath = Join-Path $DataPath "WinAdmin.db"
# Recommended: persist the variable in web.config or appsettings.Production.json (see docs/01-deploy-iis.md).

Start-Website -Name $SiteName
Write-Host "`nDone. WinAdmin is available at http://localhost:$Port" -ForegroundColor Green
Write-Host "The initial admin key will be written to $PhysicalPath\bootstrap-key.txt on the first request." -ForegroundColor Yellow
Write-Host "IMPORTANT: make sure the '$ServiceAccount' account is a member of the local Administrators group" -ForegroundColor Yellow
Write-Host "           and has the 'Shut down the system' privilege (SeShutdownPrivilege)." -ForegroundColor Yellow
