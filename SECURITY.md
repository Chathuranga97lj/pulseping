# Security policy

## Reporting a problem

If you find a security problem in PulsePing, please **don't open a public issue**. Report it privately instead:

- On GitHub, open the repository's **Security** tab and choose **Report a vulnerability**, or
- Contact the maintainer, [@Chathuranga97lj](https://github.com/Chathuranga97lj), directly.

Please include what you found, how to reproduce it, and which version you used (shown in the window title). You'll get a reply as soon as possible, and credit in the changelog if you'd like it.

## What PulsePing does

So you know what to expect from the app:

- **Network:** it sends only the probes you choose (HTTP HEAD, ICMP ping or a TCP connection that closes straight away) to your selected target, plus a ping to your own router. It sends no data, analytics or update checks.
- **Files:** it writes only `%APPDATA%\PulsePing\settings.ini`, `%APPDATA%\PulsePing\error.log` (if an error happens), and CSV files you export yourself.
- **Registry:** it writes only the current user's "Run at startup" entry, and only when you turn on **Start with Windows**.
- **Power settings:** only when you click **Turn off** or **Restore Wi-Fi power saving** in the **Adapter** menu, it changes the power plan's Wi-Fi *Power Saving Mode* and the Wi-Fi adapter's *Allow the computer to turn off this device to save power* box.
- **Permissions:** it runs without admin rights. The only time it asks for them is for that Device Manager box: Windows shows a UAC prompt, and PulsePing starts itself as administrator just to change that one setting, then exits.
- **HTTPS:** certificate checks are never turned off, and Windows chooses the TLS version.
- **Proxies:** if a proxy configured in Windows asks for sign-in, PulsePing answers with the current Windows account, like a browser does.

## Verifying a release

Every release is built from this repository by GitHub Actions and lists the SHA-256 checksum of `PulsePing.exe`. Check your download with:

```bat
certutil -hashfile PulsePing.exe SHA256
```

You can also build the exact same source yourself with `build.bat` (Windows), `./build-linux.sh` (Linux) or `./build-macos-app.sh` and `./build-macos.sh` (on a Mac); the last three need the .NET 8 SDK. The Linux and macOS packages have their own SHA-256 files on each release: check them with `sha256sum -c` or `shasum -a 256 -c`. The macOS builds are signed ad hoc but not notarized.
