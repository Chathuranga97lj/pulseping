# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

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
