# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- **Windows installer**: `PulsePing-<version>-setup.exe` installs PulsePing for the current user, with no admin rights, to `%LOCALAPPDATA%\Programs\PulsePing`, with a Start menu shortcut (and an optional desktop one), an entry in Settings → Apps, and an option to open PulsePing when it finishes. Uninstalling closes PulsePing, removes "Start with Windows" when it points to the installed copy, and asks before deleting `%APPDATA%\PulsePing\settings.ini`. The portable `PulsePing.exe` is still released as before. Build it locally with `build-installer.bat` and Inno Setup 6.
- Releases now include the installer and its SHA-256 checksum, and CI builds the installer on every push.
- Code signing for the Windows exe, the installer and its uninstaller, with timestamps, through Azure Artifact Signing (formerly Trusted Signing) or a PFX certificate. It runs for release tags once signing secrets are set, and is skipped with a log line otherwise. See `docs/signing.md`.
- winget manifests for `PulsePing.PulsePing` (user scope, silent install), filled in with each release's version and installer checksum, and a guide to submitting them (`docs/winget.md`).
- A **Download** section on the website with a card for Windows, macOS and Linux. Each button downloads the right file from the latest release and shows its size, and the card for the visitor's own system is marked. The header's Download button now jumps to it.

### Fixed
- When every probe to the target fails (or 80% or more do) while the router answers, the diagnosis now says "Target not answering, router is fine (… ms) — ISP or mobile data down, or the target blocks this mode" instead of blaming spikes on the ISP or game route. Thanks to Pulitha Mohotti.

## [1.5.0] - 2026-12-20

PulsePing now runs on the Mac: as a window app with a menu bar icon, and as the `pulseping` terminal command. Both were built by Chiran Pathirana, in his first contributions to the project. Thank you!

**Heads-up for Mac users:** the app is signed but not notarized, so macOS blocks it the first time. On macOS 15 or later, open it once, then click **Open Anyway** in System Settings → Privacy & Security; on macOS 12-14, right-click it and choose **Open**.

### Added
- **PulsePing for Mac app**: a window app for macOS 12 or later (Apple Silicon and Intel) with the Windows app's target presets, modes and intervals, a live latency graph with the router alongside, stat tiles, the Stable/Spiky/Unstable verdict and diagnosis, an activity log with CSV export, a menu bar icon that shows the connection's state, a mini view, drop/recovery notifications, Keep Mac awake, Start at login, and English/Sinhala/Tamil with System/Light/Dark themes. Built with Avalonia, sharing the probe, stats, preset and translation code. `build-macos-app.sh` makes ad-hoc signed `PulsePing-<version>-macOS-arm64.dmg` / `-x64.dmg` (and .zip); CI builds them and releases include them.
- New Sinhala and Tamil strings for the Mac app (*Keep Mac awake while running*, *Start at login*, *Mini view*, *Notify on drops*, *Custom target*, *Close to menu bar*). The Tamil ones would benefit from a native speaker's review.
- **PulsePing for macOS**: the `pulseping` terminal command now runs on macOS 12 or later, released as self-contained, ad-hoc signed `pulseping-osx-arm64.tar.gz` (Apple Silicon) and `pulseping-osx-x64.tar.gz` (Intel), with `install.sh` and an optional launchd agent (`./install.sh --service`). Built with the new `build-macos.sh`; CI builds and smoke-tests it on a macOS runner and adds it to releases.
- On macOS the router is found with `route -n get default` when .NET reports no default gateway.
- When the connection is lost, `pulseping` now says why: the computer lost its network (Wi-Fi or cable disconnected), the router isn't answering, or the router answers and the problem is the ISP or mobile network. The recovery line repeats the cause.
- `--notify`: a desktop notification when the connection drops and when it comes back (Notification Center with a sound on macOS, `notify-send` on Linux).

## [1.4.0] - 2026-12-19

PulsePing now runs on Linux too, as the `pulseping` terminal command. The Wi-Fi power saving switch and the project website were built by Pulitha Mohotti, and the Sinhala and Tamil translations by Umesh Tharuka. Thank you!

**Heads-up:** turning off Wi-Fi power saving is the one thing in PulsePing that asks for admin rights (once, through Windows' UAC prompt). Everything else still runs as you.

### Added
- **PulsePing for Linux**: a `pulseping` terminal command with the same probes, rolling stats, Stable/Spiky/Unstable verdict and router-vs-ISP diagnosis, plus presets (`pulseping hutch`), a quiet keep-alive mode (`-q`), CSV logging, drop/recovery alerts and sleep/wake handling. Released as self-contained `pulseping-linux-x64.tar.gz` and `-arm64.tar.gz` (no .NET needed), with `install.sh` and an optional systemd user service.
- Sinhala and Tamil UI translations with a **Language** button in the header (English fallback for untranslated labels). Thanks to Umesh Tharuka.
- One-click switch for Wi-Fi power saving: the **Adapter** menu shows whether it's on and has **Turn off Wi-Fi power saving**, which sets the power plan's Wireless Adapter *Power Saving Mode* to Maximum Performance (plugged in and on battery) and unticks Device Manager's *Allow the computer to turn off this device to save power* for the Wi-Fi adapter. The Device Manager part needs admin rights, so Windows asks once (UAC); saying No leaves it as it was. **Restore Wi-Fi power saving** puts back the earlier values, saved as `WifiPowerBackup=` in `settings.ini`. The items don't appear on PCs without Wi-Fi.
- A user guide in English and Sinhala (`docs/USER_GUIDE.md`, `docs/USER_GUIDE.si.md`): every feature, recommended settings for hotspots, gaming and VPNs, data usage, troubleshooting and answers to common questions.
- A project website at `docs/index.html`: a single static page (no build step, no trackers) that GitHub Pages can serve from the `/docs` folder. It has light and dark themes and works on phones.

### Fixed
- HTTP probe failures that .NET reports only as "UnknownError" now show the real reason (connection refused, DNS lookup failed, TLS error, proxy refused).
- Translated captions no longer overlap the dropdowns next to them, and the Activity buttons widen to fit longer words.

## [1.3.0] - 2026-12-18

The light theme, the network adapter picker and the UI polish in this release were built by Pulitha Mohotti. Thank you!

### Added
- Light theme. A new **Theme** button picks System (the default, follows Windows' light/dark app mode, also while PulsePing is running), Light or Dark. The choice applies at once to the main window, Mini View, Regions window, menus and title bar, and is saved as `Theme=` in `settings.ini`. Older settings files without it use System.
- Choose the network adapter to probe from: a new **Adapter** button in the header lists the connected adapters plus **Automatic** (the default, as before). HTTP, TCP and ICMP probes are sent from that adapter's address, and the router probe pings that adapter's router. Saved as `Adapter=` in `settings.ini`; an adapter that isn't connected falls back to Automatic with one log line. Command-line mode has a matching `--adapter <name or id>` option.

### Changed
- Mini View: two lines with the live ping and the target's name on top and jitter, loss and router ping below, so nothing is cut off at 125% scaling and up. It shows **Stopped** (with a dimmed trace) when pinging stops instead of the last result, and **Waiting…** until the first probe of a run comes back.
- Mini View: a close button, Start/Stop pinging in its right-click menu, rounded corners, edge snapping while dragging, and it can no longer be dragged or left off-screen. Opening it no longer takes focus from the app in front.
- The **Mini** button is highlighted while the Mini View is open, and its tooltip explains how to move, open and close the overlay.
- The diagnosis line under the controls is colored by its verdict (green, amber or red) and ends in "…" with the full text as a tooltip when it doesn't fit.
- The activity log says "No activity yet" instead of showing an empty box, and Copy, Export CSV and Clear are greyed out until there's something to copy, export or clear.
- Activity log: every line has a time, including Started, Stopped and network events, which now show with a colored dot in the normal font so they stand out from probe results. Failed probes get a red-tinted row with a red edge. The router column reads "Router 3.0 ms" (red when the router probe fails) instead of "GW".
- Status pill: a rounded badge that no longer looks like a button, with a hollow dot when stopped and a glowing one while pinging. It says "Measuring…" until there are enough probes to rate the connection, and hovering it explains the rating (for example "Jitter 16 ms, 1 spike"). The Regions button has a tooltip too.
- Stats: hovering a stat explains it (what P95, jitter, spikes and loss mean). Stats with no data yet show a quiet dash, Spikes shows how many probes it counts from ("2 of 118"), and a failed last probe reads "Failed" instead of "FAIL".
- Latency graph: a time axis under the plot shows how far back it goes ("10 min ago" at 5 s, following the interval) up to "now", with the Target / Router legend between them instead of over the lines. The y-axis shows "ms" once instead of on every label, the dashed spike line is labelled with its limit, and the empty graph says "Waiting for the first probe…" once pinging has started.
- Regions window: the column header (Region / Avg / Jitter / Loss) shows again, all six regions fit without a scroll bar covering the Loss column, rows are numbered with a **Best** tag on the top one, and the selected row is marked. It shows progress while testing, keeps your selection while results come in, explains how regions are ranked, and Enter / Esc monitor or close.
- The theme follows Windows by default, so PulsePing now opens in light mode on PCs set to light app mode. Use the **Theme** button to pick Dark.
- The options at the bottom of the window sit in their own card lined up with the rest, grouped as startup (Start with Windows, Start pinging when the app opens) and window (Minimize to tray, Keep PC awake). Each has a tooltip explaining what it does, empty check boxes are easier to see, and options that are on read brighter.

### Fixed
- The Regions window's column header (Region, Avg, Jitter, Loss) was never drawn.
- The latency graph's top label no longer wraps onto two lines when it reaches four digits (for example "2000 ms").

### Security
- Windows now chooses the TLS version (TLS 1.2 or 1.3 on Windows 10/11). PulsePing no longer turns on the outdated TLS 1.0 and 1.1 itself.
- The GitHub build runs with read-only permissions. Only the release job, which runs for version tags, can publish.
- GitHub Actions are pinned to exact commits, so a moved or hijacked tag can't change the build.
- Each release lists the SHA-256 checksum of `PulsePing.exe` and attaches it as `PulsePing.exe.sha256`.
- New `SECURITY.md` explaining how to report a problem and what the app does, plus README FAQ entries on what PulsePing sends and stores, and on proxy sign-in.

## [1.2.0] - 2026-12-17

### Added
- A third probe mode, **TCP Connect**, for game servers and hosts that block ping. It times a TCP handshake to `host:port`, `[IPv6]:port` or a URL's port (443 if none is given) and closes the connection at once. Presets use their HTTPS port 443. If a host has several addresses (for example IPv6 and IPv4), each is tried in turn until one connects. Failures show as "Connection refused", "Timed out" or "DNS lookup failed". *(Pulitha Mohotti)*
- The tray tooltip now shows the probe mode (HTTP, ICMP or TCP).
- Gaming stability stats: P95 latency, spike count (above a configurable threshold) and a Stable / Spiky / Unstable status pill. *(Kaveesha Nirooshan)*
- Router probe: pings your router alongside the target and tells you whether lag comes from your Wi-Fi/router or from the ISP. The router is looked up again after a network change or 3 failed router probes. *(Kaveesha Nirooshan)*
- Valorant region estimates (AWS Mumbai, Singapore, Bahrain, Hong Kong, Tokyo, Frankfurt) and a **Regions** tool that ranks them. These ping AWS data centres in Valorant's server cities, not Riot's own game servers, so they're labelled as estimates. *(Kaveesha Nirooshan)*
- Mini overlay: a small always-on-top window with the live ping. *(Kaveesha Nirooshan)*
- Activity log: Copy, Export CSV and Clear buttons, and slow "new connection" probes are marked. *(Kaveesha Nirooshan)*
- A 0.5 s interval.
- Command line mode for scripts: `PulsePing.exe --probe <target> [--mode http|icmp|tcp] [--count N] [--interval ms] [--timeout ms]` runs probes with no window, prints each result and a summary (loss, min/avg/max, jitter), and exits with 0 (all succeeded), 1 (a probe failed) or 2 (bad arguments). It works while the tray app is running and leaves the settings alone. *(Pulitha Mohotti)*

### Changed
- Refreshed layout with grouped cards, and a two-line latency graph (target and router).
- The target address is no longer cached for a whole run. Windows already caches DNS, and a cached address kept failing after switching Wi-Fi, connecting a VPN or waking on another network.
- "ReceiveFailure", "SendFailure" and "ConnectionReset" errors now show as "Connection dropped".
- README: new Quick start, Settings and Credits sections, and an FAQ entry on the Valorant region estimates.

## [1.1.0] - 2026-12-16

### Added
- Target presets with colored dots, grouped as Global (Google, Cloudflare, Google DNS, YouTube, Fast.com), Sri Lanka (Hutch, Dialog, SLT-Mobitel, Airtel) and Custom.
- Three saved Custom URL slots.
- An address box showing exactly what is being probed for the selected preset and mode.
- A Target submenu in the tray menu for quick switching.
- Automated tests (`test.bat`, `tests/Tests.cs`), run on every build in GitHub Actions.
- Unexpected errors are written to `%APPDATA%\PulsePing\error.log`, with a message pointing to it, instead of a raw crash dialog.
- README FAQ covering online games, VPNs, SmartScreen and logs.

### Changed
- Changing the target or mode while running now restarts the probes instead of being blocked.
- Mode moved next to Interval.
- Settings now store `TargetId` and `Custom1-3`. An existing v1.0.0 custom target moves to Custom URL 1 automatically.
- Modernized the window: dark title bar, layout on an 8 px grid, rounded stat tiles and cards, a status pill, a flat Start/Stop button with hover and pressed states, dark drop-downs, check boxes and log scrollbar, and a smoother latency graph with a gradient fill. Uses Segoe UI Variable on Windows 11.
- HTTP 407, 502 and 504 now count as failed probes. These come from a proxy or gateway that couldn't reach the real server, so counting them as successes hid outages.
- Behind a corporate proxy, probes now sign in with the current Windows account instead of failing with HTTP 407.
- The User-Agent now includes the real app version.
- The window is slightly shorter (664 px), so it fits a 1366×768 screen at 100% scaling.

### Fixed
- The window no longer opens with its title bar above the top of the screen when it's taller than the screen (high display scaling on small screens).
- "Start with Windows" is repaired automatically when the `.exe` has been moved or re-downloaded to another folder.
- After the PC wakes from sleep, failures for up to 30 seconds while the network reconnects no longer trigger "connection lost" or count toward the stats.
- Settings are saved through a temporary file, so a crash or Windows shutdown mid-save can't leave an empty settings file.
- ICMP mode no longer keeps the square brackets around an IPv6 address taken from a URL (for example, `http://[::1]/`).
- Switching between HTTP and ICMP while a custom target is running now restarts the probes, so the stats no longer mix both modes.
- ICMP mode now ignores a `:port` in the address (for example, `1.2.3.4:27015`) instead of failing every probe.
- Avg, Min, Max and Jitter now show "—" when no successful probes are left in the window, instead of old values.
- Jitter is no longer measured across a failed probe.
- The first probe after a restart or target change is no longer skipped while an earlier probe is still waiting.

## [1.0.0] - 2026-12-15

### Added
- HTTP HEAD and ICMP ping probe modes with a custom target.
- Probe interval presets from 1 s (Turbo) to 60 s.
- Live stats over the last 120 probes: last, average, min and max latency, jitter and packet loss.
- Live latency graph with failed probes marked in red.
- Activity log with copy and clear.
- System tray icon showing connection health; minimize or close to the tray.
- Alerts when the connection is lost (3 failures in a row) and when it comes back.
- Options for starting with Windows, starting pinging automatically, and keeping the PC awake.
- One-click `build.bat` that needs no installed SDK, and a GitHub Actions build and release workflow.

[Unreleased]: https://github.com/Chathuranga97lj/pulseping/compare/v1.5.0...HEAD
[1.5.0]: https://github.com/Chathuranga97lj/pulseping/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/Chathuranga97lj/pulseping/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/Chathuranga97lj/pulseping/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/Chathuranga97lj/pulseping/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/Chathuranga97lj/pulseping/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/Chathuranga97lj/pulseping/releases/tag/v1.0.0
