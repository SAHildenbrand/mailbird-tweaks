<#
.SYNOPSIS
  Builds MailbirdTweaks and packages the installable zip.

.DESCRIPTION
  Compiles src/MailbirdTweaks against the Avalonia assemblies inside your Mailbird 4 install,
  copies the fresh DLL into installer/ (so that folder is always a ready-to-run install),
  then packages installer/ as release/MailbirdTweaks-v<version>.zip (the file to attach to a GitHub release).

.PARAMETER DevTools
  Maintainers only: builds a variant with the screenshot tool (src/MailbirdTweaks/DevCapture.cs)
  to artifacts\dev\MailbirdTweaks.dll, and leaves installer\ and release\ untouched.

.EXAMPLE
  ./build.ps1
  ./build.ps1 -MailbirdDir "D:\Mailbird\current"
  ./build.ps1 -DevTools
#>
param(
  [string]$MailbirdDir = (Join-Path $env:LOCALAPPDATA 'MailbirdForWindows\current'),
  [string]$Configuration = 'Release',
  [switch]$DevTools
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$proj = Join-Path $root 'src\MailbirdTweaks\MailbirdTweaks.csproj'

if (-not (Test-Path (Join-Path $MailbirdDir 'Avalonia.Base.dll'))) {
  throw "Mailbird's Avalonia assemblies were not found in '$MailbirdDir'. Install Mailbird 4 or pass -MailbirdDir."
}

[xml]$xml = Get-Content $proj
$version = ($xml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)

if ($DevTools) {
  $devOut = Join-Path $root 'artifacts\dev'
  dotnet build $proj -c $Configuration "-p:MailbirdDir=$MailbirdDir" "-p:DefineConstants=DEVTOOLS" -o $devOut -nologo
  if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed' }
  Write-Host "`nDev build (with screenshot tool): $devOut\MailbirdTweaks.dll" -ForegroundColor Yellow
  return
}

dotnet build $proj -c $Configuration "-p:MailbirdDir=$MailbirdDir" -nologo
if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed' }

$installer = Join-Path $root 'installer'
Copy-Item (Join-Path $root "src\MailbirdTweaks\bin\$Configuration\net10.0\MailbirdTweaks.dll") $installer -Force
Write-Host "Updated installer\MailbirdTweaks.dll"

$name  = "MailbirdTweaks-v$version"
$stage = Join-Path $root "artifacts\$name"
$zip   = Join-Path $root "release\$name.zip"

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $root 'release') -Force | Out-Null
Copy-Item (Join-Path $installer '*') $stage
Copy-Item (Join-Path $root 'LICENSE') $stage

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $stage -DestinationPath $zip
Write-Host "`nPackage ready: $zip" -ForegroundColor Green
