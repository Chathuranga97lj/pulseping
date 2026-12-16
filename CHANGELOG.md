# Changelog

All notable changes to this project are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Target presets with colored dots, grouped as Global (Google, Cloudflare, Google DNS, YouTube, Fast.com), Sri Lanka (Hutch, Dialog, SLT-Mobitel, Airtel) and Custom.
- Three saved Custom URL slots.
- An address box showing exactly what is being probed for the selected preset and mode.
- A Target submenu in the tray menu for quick switching.

### Changed
- Changing the target or mode while running now restarts the probes instead of being blocked.
- Mode moved next to Interval.
- Settings now store `TargetId` and `Custom1-3`. An existing v1.0.0 custom target moves to Custom URL 1 automatically.
- Modernized the window: dark title bar, layout on an 8 px grid, rounded stat tiles and cards, a status pill, a flat Start/Stop button with hover and pressed states, dark drop-downs, check boxes and log scrollbar, and a smoother latency graph with a gradient fill. Uses Segoe UI Variable on Windows 11.

### Fixed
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