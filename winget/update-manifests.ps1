<#
Fills in the winget manifest templates in this folder for one release and writes them to
dist\winget\<version>\ (or -OutDir), ready for "wingetcreate submit" (see docs/winget.md).

  powershell -File winget\update-manifests.ps1 -Version 1.6.0 -InstallerPath dist\PulsePing-1.6.0-setup.exe
  powershell -File winget\update-manifests.ps1 -Version 1.6.0 -Sha256 <64 hex digits>

The SHA-256 must be that of the installer attached to the GitHub release, byte for byte.
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [string]$Sha256,
    [string]$InstallerPath,
    [string]$ReleaseDate = (Get-Date -Format 'yyyy-MM-dd'),
    [string]$OutDir
)

$ErrorActionPreference = 'Stop'

$Version = $Version.TrimStart('v')
if ($Version -notmatch '^\d+\.\d+\.\d+$')
{
    throw "Version must look like 1.6.0, not '$Version'."
}
if ($InstallerPath)
{
    $Sha256 = (Get-FileHash -Path $InstallerPath -Algorithm SHA256).Hash
}
if (-not $Sha256 -or $Sha256 -notmatch '^[0-9a-fA-F]{64}$')
{
    throw 'Give -InstallerPath, or -Sha256 with the 64-digit SHA-256 of the release installer.'
}
if ($ReleaseDate -notmatch '^\d{4}-\d{2}-\d{2}$')
{
    throw "ReleaseDate must look like 2026-12-31, not '$ReleaseDate'."
}

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $OutDir)
{
    $OutDir = Join-Path $here "..\dist\winget\$Version"
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$utf8 = New-Object System.Text.UTF8Encoding($false)
foreach ($template in Get-ChildItem -Path $here -Filter 'PulsePing.PulsePing*.yaml')
{
    $text = [IO.File]::ReadAllText($template.FullName)
    # Drop the "Template:" comment line; keep the schema line for editors.
    $text = [Regex]::Replace($text, '(?m)^# Template:.*\r?\n', '')
    $text = $text.Replace('__VERSION__', $Version).Replace('__SHA256__', $Sha256.ToUpperInvariant()).Replace('__RELEASE_DATE__', $ReleaseDate)
    if ($text -match '__[A-Z0-9_]+__')
    {
        throw "Unfilled placeholder $($Matches[0]) in $($template.Name)."
    }
    $out = Join-Path $OutDir $template.Name
    [IO.File]::WriteAllText($out, $text, $utf8)
    Write-Host "Wrote $out"
}
