# Contributing to PulsePing

Thanks for helping out! Bug reports, ideas and pull requests are all welcome.

## Getting started

1. Fork the repo and create a branch from `main`, for example `feature/csv-export` or `fix/tray-icon`.
2. Build with `build.bat`. The app is written to `dist\PulsePing.exe`. `build-installer.bat` also builds the installer when [Inno Setup 6](https://jrsoftware.org/isdl.php) is installed. You can also open `src/PulsePing/PulsePing.csproj` in Visual Studio. For the Linux command, install the .NET 8 SDK and run `./build-linux.sh`. On a Mac, `./build-macos-app.sh` builds the window app (`src/PulsePing.Mac`, Avalonia) and `./build-macos.sh` the macOS command. It shares `Prober.cs`, `StatsCalculator.cs`, `NetAdapter.cs` and `TargetPreset.cs` with the Windows app, so keep those free of Windows-only calls that run on Linux.
   Run `test.bat` to build and run the automated tests. They also run on every push and pull request. If you change address parsing, HTTP status handling, presets or settings, add a check to `tests/Tests.cs`.
3. Make your change, then test it by hand:
   - start and stop pinging
   - both probe modes
   - closing to the tray and reopening
   - "Start with Windows"
4. Open a pull request that describes what changed and why. Add screenshots for UI changes.

## Ground rules

- **Stick to C# 5 syntax.** `build.bat` uses the C# compiler built into Windows, which only understands C# 5. That means no `$"..."` strings, no `?.`, no `=>` methods or properties, no `nameof`, and no `out var`. The `.csproj` pins `LangVersion` to 5, so Visual Studio will flag these for you.
- **No runtime dependencies.** The app should stay a single portable `.exe` with no NuGet packages at runtime.
- **Keep it light.** PulsePing runs all day in the tray, so watch CPU, memory and network use.
- **Match the existing style:** 4-space indentation and braces on new lines. `.editorconfig` handles most of this.
- **For a user-visible change,** add a line under "Unreleased" in [CHANGELOG.md](CHANGELOG.md).

## Releasing (maintainers)

1. Update the version in `src/PulsePing/Properties/AssemblyInfo.cs`.
2. Move the "Unreleased" notes in `CHANGELOG.md` under the new version.
3. Commit, then tag and push:
   ```
   git tag v1.1.0
   git push origin v1.1.0
   ```
   GitHub Actions builds `PulsePing.exe` and the installer `PulsePing-<version>-setup.exe` (the tag must match the version in `AssemblyInfo.cs`), signs both when signing secrets are set ([docs/signing.md](docs/signing.md)), and attaches them with their SHA-256 checksums to a new GitHub Release.
4. Submit the new version to winget with the `winget-manifests` artifact of that run ([docs/winget.md](docs/winget.md)).
