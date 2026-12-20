# Publishing PulsePing on winget

[winget](https://learn.microsoft.com/windows/package-manager/) is the package manager built into Windows 10 and 11. Once PulsePing is in the community repository [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs), anyone can install and update it with:

```powershell
winget install PulsePing.PulsePing
winget upgrade PulsePing.PulsePing
```

The package uses the per-user installer (`PulsePing-<version>-setup.exe`), so it installs without admin rights.

## What's in this repository

| File | What it is |
| --- | --- |
| `winget/PulsePing.PulsePing.yaml` | Version manifest template |
| `winget/PulsePing.PulsePing.installer.yaml` | Installer manifest template: Inno Setup installer, user scope, silent switches (`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-`), the installer URL and SHA-256 |
| `winget/PulsePing.PulsePing.locale.en-US.yaml` | Default locale manifest template: name, publisher, description, license, tags |
| `winget/update-manifests.ps1` | Fills in the version, the installer's SHA-256 and the release date |

The templates use manifest schema 1.10.0 and the placeholders `__VERSION__`, `__SHA256__` and `__RELEASE_DATE__`. Change the description or tags in the templates; the next release picks them up.

**For every release,** the workflow runs `update-manifests.ps1` with the installer it just built and uploads the filled-in manifests as the **`winget-manifests`** artifact of that run (Actions → the tag's run → Artifacts). Its hash is exactly that of the installer attached to the release.

To make them by hand, download the release's installer and run:

```powershell
powershell -File winget\update-manifests.ps1 -Version 1.6.0 -InstallerPath PulsePing-1.6.0-setup.exe
```

They are written to `dist\winget\1.6.0\`.

**Before the first submission,** if you plan to sign releases, consider waiting for the first signed one: winget's validation runs SmartScreen and antivirus checks, which unsigned installers fail more often. A signed later release changes the hash, so that version simply gets new manifests.

## Test the manifests locally

```powershell
winget validate --manifest dist\winget\1.6.0
winget settings --enable LocalManifestFiles     # once, in an admin prompt
winget install --manifest dist\winget\1.6.0
winget uninstall PulsePing.PulsePing
```

`winget install --manifest` downloads the installer from the release URL in the manifest, so the release must be published first.

## First submission (new package)

You need a GitHub account; the pull request is opened from your fork of microsoft/winget-pkgs. The first time, the Microsoft CLA bot asks you to sign the Contributor License Agreement in a comment.

1. Install [wingetcreate](https://github.com/microsoft/winget-create): `winget install Microsoft.WingetCreate`
2. Create a GitHub personal access token (classic) with the `public_repo` scope, or let wingetcreate sign you in through the browser.
3. Download the `winget-manifests` artifact of the release run and unzip it, then submit the folder for the version:

   ```powershell
   wingetcreate submit --prtitle "New package: PulsePing.PulsePing version 1.6.0" --token <your token> .\1.6.0
   ```

   (Leave out `--token` to sign in interactively.) wingetcreate forks microsoft/winget-pkgs for you, puts the files under `manifests/p/PulsePing/PulsePing/1.6.0/` and opens the pull request.
4. Watch the pull request. The validation pipeline installs and uninstalls PulsePing in a VM and labels the PR. Reply to moderators' questions there; a first package usually takes a few days.

The identifier `PulsePing.PulsePing` follows winget's `Publisher.Package` convention and can't be changed easily once published. If you'd rather use another publisher name (for example your GitHub name), change `PackageIdentifier` in all three templates before the first submission, and the `winget install` lines in this guide.

## Later releases

After the package is in winget, update it for each release with either:

- the release run's `winget-manifests` artifact, as above (`wingetcreate submit .\1.7.0`), or
- wingetcreate alone, which downloads the installer and computes the hash itself:

  ```powershell
  wingetcreate update PulsePing.PulsePing --version 1.7.0 --urls https://github.com/Chathuranga97lj/pulseping/releases/download/v1.7.0/PulsePing-1.7.0-setup.exe --submit --token <your token>
  ```

The installer's `AppId` (in `installer/PulsePing.iss`) and the `ProductCode` in the installer manifest must stay the same, or winget treats a new version as a different app.

Automating this from the release workflow (for example with `vedantmgoyal9/winget-releaser`) needs a token with write access to a fork of microsoft/winget-pkgs stored as a secret. It's left manual on purpose.
