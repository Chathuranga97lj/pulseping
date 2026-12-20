# Code signing for Windows releases

Signed releases stop most Windows SmartScreen warnings ("Windows protected your PC") and show **PulsePing contributors** (or the name on the certificate) as the publisher instead of "Unknown publisher".

The release workflow (`.github/workflows/build.yml`) is ready for it. On a `v*` tag it signs, in this order:

1. `PulsePing.exe` (the portable app, which is also the file the installer installs),
2. the installer's uninstaller, while Inno Setup builds it,
3. `PulsePing-<version>-setup.exe`.

Every signature uses SHA-256 and an RFC 3161 timestamp, so it stays valid after the certificate expires. All signing goes through [`installer/sign.ps1`](../installer/sign.ps1).

**Without signing secrets nothing changes:** the workflow logs `Code signing skipped: no signing secrets are set` and publishes unsigned files, as before. Forks, pull requests and pushes to `main` never sign, even when secrets exist; only `v*` tags do.

Pick **one** of the options below. Setting up any of them (buying a certificate, creating an Azure account, applying to SignPath) is the maintainer's decision; nothing in this repository signs up for anything.

## Option 1: Azure Artifact Signing (formerly Trusted Signing)

Microsoft's managed signing service, and the cheapest real option: the Basic plan is a monthly fee (about US$10 at the time of writing, check the [pricing page](https://azure.microsoft.com/products/artifact-signing)) with a few thousand signatures included. Microsoft keeps the private key, and its certificates build SmartScreen reputation like an OV certificate.

**Who can use it:** Microsoft verifies your identity first. Organizations need a few years of verifiable history; individual developers are accepted in some countries (check the current eligibility list in the [Artifact Signing docs](https://learn.microsoft.com/azure/artifact-signing/)).

**Setup**

1. In an Azure subscription, create an **Artifact Signing account** (resource provider `Microsoft.CodeSigning`). Note its **region endpoint**, for example `https://eus.codesigning.azure.net/` for East US. It must match the account's region, or signing fails with 403.
2. Complete **identity validation** in the account, then create a **certificate profile** of type *Public Trust*. Note its name.
3. In Microsoft Entra ID, create an **app registration** for GitHub Actions and a **client secret** for it.
4. On the Artifact Signing account (or the certificate profile), give that app registration the **Artifact Signing Certificate Profile Signer** role (shown as *Trusted Signing Certificate Profile Signer* in older portals).
5. Add these **repository secrets** (GitHub → Settings → Secrets and variables → Actions → New repository secret):

| Secret | Value |
| --- | --- |
| `ARTIFACT_SIGNING_ENDPOINT` | The region endpoint, e.g. `https://eus.codesigning.azure.net/` |
| `ARTIFACT_SIGNING_ACCOUNT` | The Artifact Signing **account** name (not your e-mail) |
| `ARTIFACT_SIGNING_PROFILE` | The certificate profile name |
| `AZURE_TENANT_ID` | The Entra ID tenant (directory) ID |
| `AZURE_CLIENT_ID` | The app registration's application (client) ID |
| `AZURE_CLIENT_SECRET` | The app registration's client secret |

`sign.ps1` downloads Microsoft's signing plug-in (`Microsoft.ArtifactSigning.Client` from nuget.org, pinned to a fixed version in the script), writes a temporary `metadata.json`, and runs the Windows SDK's `signtool` with it. Timestamps come from `http://timestamp.acs.microsoft.com`. The plug-in needs the .NET 8 runtime, which GitHub's Windows runners have.

The client secret expires (at most after two years in Entra ID). Put a reminder in your calendar to replace it.

## Option 2: a certificate file (PFX)

Use this with an OV or EV code signing certificate from a certificate authority (Sectigo, DigiCert, SSL.com, Certum and others), **if** the certificate can be exported as a `.pfx`. Since June 2023, new publicly trusted code signing certificates must keep their keys on hardware (a USB token or a cloud HSM), so most new certificates **can't** be used this way. Certum's and SSL.com's cloud signing services, for example, need their own tools; the PFX option fits older certificates and private CAs.

**Setup**

1. Encode the .pfx file as base64. In PowerShell:

   ```powershell
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\path\to\certificate.pfx")) | Set-Clipboard
   ```

2. Add these repository secrets:

| Secret | Value |
| --- | --- |
| `SIGNING_PFX_BASE64` | The base64 text from step 1 |
| `SIGNING_PFX_PASSWORD` | The .pfx password |

The timestamp server defaults to `http://timestamp.digicert.com`. To use your CA's, set the environment variable `SIGNING_TIMESTAMP_URL` for the two signing steps in `build.yml`.

`sign.ps1` writes the certificate to a temporary file only while `signtool` runs, and deletes it afterwards. If both options are configured, Artifact Signing wins.

## Option 3: SignPath Foundation (free for open source)

[SignPath.io](https://signpath.io/) signs open-source projects for free through the [SignPath Foundation](https://signpath.org/): the certificate is issued to the SignPath Foundation, which checks that releases are built from the public source code by CI. You apply with the project, agree to their terms (for example: an OSI license, which PulsePing's MIT license is, and releases built only by GitHub Actions), and each release needs approval in SignPath.

SignPath doesn't use `sign.ps1`. If you are accepted, replace the two signing steps with SignPath's GitHub action (`signpath/github-action-submit-signing-request`), which uploads the unsigned artifact, waits for approval and downloads the signed files. Sign `PulsePing.exe` first, build the installer from the signed exe, then sign the installer in a second request. Their onboarding gives you the organization ID, project slug and signing policy, and an API token to store as a secret (for example `SIGNPATH_API_TOKEN`).

## Signing locally

`build-installer.bat` runs the same signing when the same variables are set in the command prompt, for example:

```bat
set SIGNING_PFX_BASE64=...
set SIGNING_PFX_PASSWORD=...
build-installer.bat
```

`powershell -File installer\sign.ps1 -Check` prints which method would be used (`artifact`, `pfx` or `none`). It needs `signtool.exe` from the Windows 10/11 SDK.

## Checking a signed release

Right-click the file → **Properties** → **Digital Signatures**, or in PowerShell:

```powershell
Get-AuthenticodeSignature .\PulsePing-1.6.0-setup.exe | Format-List Status, SignerCertificate, TimeStamperCertificate
```

`Status` should be `Valid`, and `TimeStamperCertificate` should be set.

## Keeping secrets safe

- Never commit a `.pfx`, a client secret or a `metadata.json` with secrets to the repository. Repository secrets are masked in logs and aren't given to workflows run from forks.
- The signing steps read secrets only for `v*` tag builds. Restrict who can push tags (GitHub → Settings → Rules → Rulesets, target tags `v*`) so only maintainers can trigger a signed build.
