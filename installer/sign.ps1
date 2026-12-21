<#
Signs files with Authenticode (SHA-256, RFC 3161 timestamp), for PulsePing releases.

  powershell -File installer\sign.ps1 dist\PulsePing.exe [more files]
  powershell -File installer\sign.ps1 -Check      # prints the method that would be used

The method comes from environment variables (see docs/signing.md):

  Azure Artifact Signing (formerly Trusted Signing):
    ARTIFACT_SIGNING_ENDPOINT   e.g. https://eus.codesigning.azure.net/
    ARTIFACT_SIGNING_ACCOUNT    the Artifact Signing account name
    ARTIFACT_SIGNING_PROFILE    the certificate profile name
    AZURE_TENANT_ID, AZURE_CLIENT_ID, AZURE_CLIENT_SECRET   an app registration with the
                                "Artifact Signing Certificate Profile Signer" role
  A PFX certificate:
    SIGNING_PFX_BASE64          the .pfx file, base64-encoded
    SIGNING_PFX_PASSWORD        its password
    SIGNING_TIMESTAMP_URL       optional, default http://timestamp.digicert.com

With neither set, it prints a "skipping" line and exits 0, so forks and local builds still work.
#>
param(
    [switch]$Check,
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$Files
)

$ErrorActionPreference = 'Stop'

# Pinned so a new package can't change what signs releases. Update on purpose.
$DlibPackage = 'microsoft.artifactsigning.client'
$DlibVersion = '1.0.128'

function Get-SignMethod
{
    if ($env:ARTIFACT_SIGNING_ENDPOINT -and $env:ARTIFACT_SIGNING_ACCOUNT -and $env:ARTIFACT_SIGNING_PROFILE)
    {
        return 'artifact'
    }
    if ($env:SIGNING_PFX_BASE64)
    {
        return 'pfx'
    }
    return 'none'
}

function Find-SignTool
{
    $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $tool = Get-ChildItem -Path $kits -Filter signtool.exe -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.Directory.Name -eq 'x64' -and $_.Directory.Parent.Name -match '^\d+(\.\d+){2,3}$' -and $_.Directory.Parent.Name -notlike '10.0.20348*' } |
        Sort-Object { [version]$_.Directory.Parent.Name } -Descending |
        Select-Object -First 1
    if (-not $tool)
    {
        throw 'signtool.exe not found. Install the Windows 10/11 SDK (signing tools).'
    }
    return $tool.FullName
}

function Get-Dlib
{
    $root = Join-Path $env:TEMP "pulseping-signing\$DlibPackage.$DlibVersion"
    $dlib = Join-Path $root 'bin\x64\Azure.CodeSigning.Dlib.dll'
    if (-not (Test-Path $dlib))
    {
        New-Item -ItemType Directory -Force -Path $root | Out-Null
        $nupkg = Join-Path $root 'package.zip'
        $url = "https://api.nuget.org/v3-flatcontainer/$DlibPackage/$DlibVersion/$DlibPackage.$DlibVersion.nupkg"
        Write-Host "Downloading $DlibPackage $DlibVersion from nuget.org"
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $url -OutFile $nupkg -UseBasicParsing
        Expand-Archive -Path $nupkg -DestinationPath $root -Force
    }
    if (-not (Test-Path $dlib))
    {
        throw "Azure.CodeSigning.Dlib.dll not found in $DlibPackage $DlibVersion."
    }
    return $dlib
}

function Invoke-SignTool([string[]]$Arguments)
{
    & $script:SignTool @Arguments
    if ($LASTEXITCODE -ne 0)
    {
        throw "signtool failed with exit code $LASTEXITCODE."
    }
}

$method = Get-SignMethod

if ($Check)
{
    Write-Output $method
    exit 0
}

if ($method -eq 'none')
{
    Write-Host 'Code signing skipped: no signing secrets are set (see docs/signing.md). The files stay unsigned.'
    exit 0
}

if (-not $Files -or $Files.Count -eq 0)
{
    throw 'No files to sign.'
}
foreach ($f in $Files)
{
    if (-not (Test-Path $f))
    {
        throw "File not found: $f"
    }
}

$script:SignTool = Find-SignTool

if ($method -eq 'artifact')
{
    $dlib = Get-Dlib
    $metadata = Join-Path $env:TEMP ("pulseping-signing\metadata-" + [guid]::NewGuid().ToString('N') + '.json')
    @{
        Endpoint = $env:ARTIFACT_SIGNING_ENDPOINT
        CodeSigningAccountName = $env:ARTIFACT_SIGNING_ACCOUNT
        CertificateProfileName = $env:ARTIFACT_SIGNING_PROFILE
        # Use the AZURE_* environment variables, not whatever else is signed in on the machine.
        ExcludeCredentials = @('ManagedIdentityCredential', 'WorkloadIdentityCredential', 'SharedTokenCacheCredential',
            'VisualStudioCredential', 'VisualStudioCodeCredential', 'AzureCliCredential',
            'AzurePowerShellCredential', 'AzureDeveloperCliCredential', 'InteractiveBrowserCredential')
    } | ConvertTo-Json | Set-Content -Path $metadata -Encoding ASCII
    try
    {
        Write-Host ("Signing with Azure Artifact Signing: " + ($Files -join ', '))
        Invoke-SignTool (@('sign', '/v', '/fd', 'SHA256', '/tr', 'http://timestamp.acs.microsoft.com', '/td', 'SHA256',
            '/dlib', $dlib, '/dmdf', $metadata) + $Files)
    }
    finally
    {
        Remove-Item -Path $metadata -Force -ErrorAction SilentlyContinue
    }
}
else
{
    $timestamp = $env:SIGNING_TIMESTAMP_URL
    if (-not $timestamp)
    {
        $timestamp = 'http://timestamp.digicert.com'
    }
    $pfx = Join-Path $env:TEMP ('pulseping-' + [guid]::NewGuid().ToString('N') + '.pfx')
    try
    {
        [IO.File]::WriteAllBytes($pfx, [Convert]::FromBase64String($env:SIGNING_PFX_BASE64))
        Write-Host ("Signing with the PFX certificate: " + ($Files -join ', '))
        $signArgs = @('sign', '/fd', 'SHA256', '/tr', $timestamp, '/td', 'SHA256', '/f', $pfx)
        if ($env:SIGNING_PFX_PASSWORD)
        {
            $signArgs += @('/p', $env:SIGNING_PFX_PASSWORD)
        }
        Invoke-SignTool ($signArgs + $Files)
    }
    finally
    {
        Remove-Item -Path $pfx -Force -ErrorAction SilentlyContinue
    }
}

Invoke-SignTool (@('verify', '/pa') + $Files)
