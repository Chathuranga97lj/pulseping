<h1 align="center">PulsePing</h1>

<p align="center">
  <strong>A lightweight network keep-alive and latency monitoring tool for Windows, macOS and Linux.</strong>
</p>

<p align="center">
  Keep your connection active. Monitor latency. Detect network instability.
</p>

<p align="center">
  <a href="https://github.com/Chathuranga97lj/pulseping/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/Chathuranga97lj/pulseping?label=Release&color=2ea44f"></a>
  <a href="https://github.com/Chathuranga97lj/pulseping/actions/workflows/build.yml"><img alt="Build status" src="https://github.com/Chathuranga97lj/pulseping/actions/workflows/build.yml/badge.svg"></a>
  <img alt="Platforms: Windows, macOS, Linux" src="https://img.shields.io/badge/Platform-Windows%20%7C%20macOS%20%7C%20Linux-0078D6">
  <img alt=".NET Framework 4.x on Windows, .NET 8 on macOS and Linux" src="https://img.shields.io/badge/.NET-Framework%204.x%20%7C%208.0-512BD4">
  <img alt="Languages: English, Sinhala, Tamil" src="https://img.shields.io/badge/Languages-English%20%7C%20Sinhala%20%7C%20Tamil-orange">
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/License-MIT-green"></a>
</p>

<p align="center">
  <a href="https://chathuranga97lj.github.io/pulseping/"><strong>Website</strong></a> ·
  <a href="https://github.com/Chathuranga97lj/pulseping/releases/latest"><strong>Download</strong></a> ·
  <a href="docs/USER_GUIDE.md"><strong>Documentation</strong></a> ·
  <a href="../../issues"><strong>Report a Bug</strong></a>
</p>

---

PulsePing sends small network requests at regular intervals to prevent connections from becoming idle while monitoring their health in real time.

It provides live latency, jitter, packet loss, connection drop detection, and router-versus-ISP diagnosis through a modern desktop interface.

Inspired by mobile network stabilizer applications, PulsePing brings the same keep-alive concept to desktop computers.

<p align="center">
  <img src="docs/screenshot.png" alt="PulsePing application screenshot" width="850">
</p>

<p align="center">
  <strong>User guides:</strong> <a href="docs/USER_GUIDE.md">English</a> · <a href="docs/USER_GUIDE.si.md">සිංහල (Sinhala)</a>
</p>

---

## Table of Contents

- [Features](#features)
- [Download](#download)
- [Installation](#installation)
  - [Windows](#windows)
  - [Linux](#linux)
  - [macOS](#macos)
- [Quick Start](#quick-start)
- [Build from Source](#build-from-source)
- [Command Line Interface](#command-line-interface)
- [How It Works](#how-it-works)
- [Settings](#settings)
- [Project Structure](#project-structure)
- [Roadmap](#roadmap)
- [FAQ](#faq)
- [Credits](#credits)
- [Security](#security)
- [Contributing](#contributing)
- [License](#license)

---

## Features

PulsePing combines network keep-alive functionality with real-time connection monitoring and diagnostics.

### Probe Modes

| Mode | What it does |
| --- | --- |
| **HTTP HEAD** | Sends lightweight HTTP requests that return headers only (under 1 KB per probe). Works on almost every network. |
| **ICMP Ping** | Performs traditional ICMP echo requests and measures actual round-trip times. Some networks block ICMP. |
| **TCP Connect** | Measures the TCP handshake time to a `host:port` (port 443 by default) and closes it without sending data. Useful for servers that block ICMP. |

### Target Presets

Choose a monitoring target with one click.

| Category | Available targets |
| --- | --- |
| **Global** | Google, Cloudflare (1.1.1.1), Google DNS (8.8.8.8), YouTube, Fast.com |
| **Valorant regions (estimates)** | AWS Mumbai, Singapore, Bahrain, Hong Kong, Tokyo and Frankfurt |
| **Sri Lankan operators** | Hutch, Dialog, SLT-Mobitel and Airtel |
| **Custom targets** | Save up to three custom URLs, IP addresses or game servers |

> [!NOTE]
> **Valorant region checker:** the **Regions** tool ranks the AWS data centres by latency, jitter and packet loss before you queue. These are estimates, not Riot's own game servers. Riot routes game traffic over its own network, so your in-game ping can differ.

### Network Diagnostics

- **Router vs. ISP diagnosis:** monitors your router alongside the selected target, so you can tell Wi-Fi/router problems apart from problems beyond your local network.
- **Automatic router detection:** detects the router again when you switch networks.
- **Network adapter selection:** sends every probe through one adapter, for example Wi-Fi while Ethernet or a VPN is also connected.
- **Automatic adapter fallback:** if the selected adapter disconnects, PulsePing uses Automatic mode meanwhile and switches back when the adapter reconnects.
- **Wi-Fi power management:** check, turn off and restore Wi-Fi power saving straight from the **Adapter** menu.

### Real-Time Statistics

Connection stability is measured over the last 120 probes:

| Latency | Stability | Overview |
| --- | --- | --- |
| Last, average and P95 latency | Jitter and spike count | Live **STABLE / SPIKY / UNSTABLE** verdict |
| Router latency | Packet loss | Router-vs-ISP diagnosis line |

The live graph shows a spike threshold line, an optional router overlay, and failed probes in red.

### Desktop Experience

- **Mini View:** a compact, draggable, always-on-top overlay showing latency, target, jitter, packet loss, router ping and a live sparkline.
- **System tray:** keeps monitoring after you close the main window. The tray icon turns green while probes succeed and red when they fail.
- **Activity log:** copy, export to CSV or clear it. Probes that had to open a new connection (and are therefore slower) are marked, so they aren't mistaken for lag.
- **Quick target switching:** change the target straight from the tray menu. Changing it while running restarts the probes automatically.
- **Adjustable intervals:** 0.5 s (Gaming), 1 s (Turbo), 2, 5, 10, 15, 30 and 60 seconds.
- **Connection alerts:** a notification after three failed probes in a row, and again when the connection comes back.
- **Keep PC awake:** optionally stops the computer from sleeping while monitoring.
- **Start with Windows:** opens minimized to the tray and starts monitoring automatically.

### Customisation

- **Languages:** English, Sinhala and Tamil. Labels without a translation stay in English.
- **Themes:** light and dark, following Windows' app mode by default.
- **Instant switching:** the theme changes at once, with no restart. The title bar, menus, Mini View and graph follow along.

### Lightweight and Portable

- Windows executable under 200 KB.
- No additional runtime to install for the Windows application.
- No telemetry or analytics.
- Portable executable, plus an optional per-user installer.
- Self-contained command-line builds for Linux and macOS.
- macOS desktop application for Apple Silicon and Intel Macs.

---

## Download

Get the latest version from **[GitHub Releases](https://github.com/Chathuranga97lj/pulseping/releases/latest)** or the **[official website](https://chathuranga97lj.github.io/pulseping/)**.

| Platform | Package | Type |
| --- | --- | --- |
| Windows 10 / 11 | `PulsePing-<version>-setup.exe` | Per-user installer (from v1.6.0) |
| Windows 10 / 11 | `PulsePing.exe` | Portable application |
| Linux x64 | `pulseping-linux-x64.tar.gz` | Command-line tool |
| Linux ARM64 | `pulseping-linux-arm64.tar.gz` | Command-line tool (Raspberry Pi and ARM boards) |
| macOS (Apple Silicon) | `PulsePing-<version>-macOS-arm64.dmg` | Desktop app |
| macOS (Intel) | `PulsePing-<version>-macOS-x64.dmg` | Desktop app |
| macOS (Apple Silicon / Intel) | `pulseping-osx-arm64.tar.gz` / `pulseping-osx-x64.tar.gz` | Command-line tool |

### Windows Downloads

**Installer** (`PulsePing-<version>-setup.exe`):

- Installs for the current Windows user, with no administrator rights needed.
- Installs to `%LOCALAPPDATA%\Programs\PulsePing`.
- Creates a Start menu shortcut and an entry in **Settings → Apps**.
- On uninstall, removes the Start with Windows entry and asks before deleting your settings.

**Portable version** (`PulsePing.exe`): save it anywhere and run it. Nothing needs to be installed.

Both versions share the same settings file: `%APPDATA%\PulsePing\settings.ini`.

> [!TIP]
> **Windows SmartScreen:** if Windows shows a warning because a release isn't code-signed, select **More info → Run anyway**.

### Verify Downloads

Each release lists SHA-256 checksums for every package and also attaches them as `.sha256` files. To verify a Windows download, run this in the folder where you saved it:

```bat
certutil -hashfile PulsePing.exe SHA256
```

If the result matches the checksum on the release page, your file is exactly the one GitHub built from this source code. For Linux and macOS, see their [installation](#installation) sections.

---

## Installation

### Windows

1. Visit the [latest GitHub release](https://github.com/Chathuranga97lj/pulseping/releases/latest).
2. Download `PulsePing.exe` (portable) or `PulsePing-<version>-setup.exe` (installer).
3. Run the downloaded file.
4. Select your monitoring target.
5. Choose a monitoring mode and interval.
6. Press **Start**.

For more detail, see [Quick Start](#quick-start).

### Linux

PulsePing for Linux is a terminal command, `pulseping`, with the same network probes, statistics and router-versus-ISP diagnosis as the Windows app. It's one self-contained file, so you don't need .NET or Mono.

| Package | Architecture |
| --- | --- |
| `pulseping-linux-x64.tar.gz` | Standard x64 PCs |
| `pulseping-linux-arm64.tar.gz` | Raspberry Pi and other ARM devices |

**Installation**

1. Download the right package from [GitHub Releases](https://github.com/Chathuranga97lj/pulseping/releases/latest).
2. Optionally, verify the checksum:

   ```sh
   sha256sum -c pulseping-linux-x64.tar.gz.sha256
   ```

3. Extract and install it for your user (no sudo; it goes to `~/.local/bin`):

   ```sh
   tar xzf pulseping-linux-x64.tar.gz
   cd pulseping-linux-x64
   ./install.sh
   ```

   To install it as a background service instead:

   ```sh
   ./install.sh --service
   ```

**Usage examples**

```sh
# Monitor Google using HTTP HEAD every 5 seconds, until Ctrl+C
pulseping

# Monitor Cloudflare using ICMP (least data)
pulseping 1.1.1.1 -m icmp

# Monitor Hutch's network using TCP every second
pulseping hutch -m tcp -i 1

# Quiet keep-alive with a CSV log
pulseping -q --csv ~/ping.csv

# List all target presets
pulseping --list
```

Each probe prints one line, with the router's latency alongside. Every 12 probes, PulsePing prints the rolling statistics (average, P95, jitter, spikes, packet loss), the connection verdict and the diagnosis. Press `Ctrl+C` for a final summary.

Options work like `ping`'s: `-i` and `-W` take **seconds** (the Windows `--probe` mode takes milliseconds).

**Background service**

`./install.sh --service` installs a systemd user service that starts at login and pings Cloudflare every 5 seconds in quiet mode (`-q`). Quiet mode logs only connection drops, recoveries and a summary every 15 minutes.

```sh
# View the logs
journalctl --user -u pulseping -f

# Change the target or interval
systemctl --user edit pulseping
```

**Wi-Fi power saving**

Wi-Fi power saving causes latency spikes on Linux too. To turn it off until the next reboot:

```sh
sudo iw dev wlan0 set power_save off
```

To keep it off with NetworkManager, create `/etc/NetworkManager/conf.d/wifi-powersave-off.conf` containing:

```ini
[connection]
wifi.powersave = 2
```

The `README.txt` included in the Linux download has more details.

**Build from source:** install the [.NET 8 SDK](https://dot.net) and run `./build-linux.sh`.

### macOS

PulsePing supports macOS 12 or later, on Apple Silicon and Intel Macs, and needs no .NET. It comes in two forms:

1. **The PulsePing app**, a graphical desktop application.
2. **The `pulseping` command**, a standalone command-line tool.

#### The PulsePing App

The Mac app has the same probes, live graph, statistics, verdict and router-versus-ISP diagnosis as the Windows app, plus notifications and a menu bar icon.

| Package | Architecture |
| --- | --- |
| `PulsePing-<version>-macOS-arm64.dmg` | Apple Silicon (M1 and later) |
| `PulsePing-<version>-macOS-x64.dmg` | Intel Macs |

**Installation**

1. Download the right `.dmg` from [GitHub Releases](https://github.com/Chathuranga97lj/pulseping/releases/latest).
2. Open the disk image.
3. Drag **PulsePing** into **Applications**.

**First launch**

> [!IMPORTANT]
> The app is signed but not notarized (notarization needs a paid Apple Developer account), so macOS blocks it the first time:
>
> - **macOS 15 (Sequoia) or later:** open PulsePing once and close the warning. Then go to **System Settings → Privacy & Security**, scroll down and select **Open Anyway**.
> - **macOS 12 to 14:** right-click PulsePing, select **Open**, then select **Open** again.
>
> After that it opens normally.

Alternatively, run this in Terminal:

```sh
xattr -dr com.apple.quarantine /Applications/PulsePing.app
```

**What's included**

- **Target, Mode and Interval** selection, with Global and Sri Lankan operator presets, or any URL, hostname, IP address or `host:port`. Changing them while running restarts at once.
- **Live graph** of the last 120 probes, with the router line, spikes marked, failed probes in red and the spike limit dashed.
- **Stat tiles:** last, average, P95, jitter, spikes, packet loss and router latency, plus the diagnosis line.
- **Menu bar icon** that turns green, orange or red with the connection. Closing the window keeps PulsePing running there (turn off *Close to menu bar* to quit instead).
- **Mini View** with the current latency and verdict.
- **Notifications** when the connection drops and comes back, saying whether Wi-Fi, the router or the ISP is the problem.
- **Activity log** with Copy, Clear and Export CSV (the same columns as `pulseping --csv`).
- **Options:** keep the Mac awake while monitoring, start monitoring when the app opens, and start at login.
- **English, Sinhala and Tamil**, and **System, Light and Dark** themes.

Settings are saved in `~/Library/Application Support/PulsePing/settings.json`.

**Build from source (on a Mac):** install the [.NET 8 SDK](https://dot.net) and run:

```sh
./build-macos-app.sh                       # current architecture
./build-macos-app.sh osx-arm64 osx-x64     # both architectures
```

The script creates `PulsePing.app`, plus a `.dmg` and `.zip` per CPU type, in `dist/macos-app/`, signed ad hoc.

#### The `pulseping` Command

| Package | Architecture |
| --- | --- |
| `pulseping-osx-arm64.tar.gz` | Apple Silicon |
| `pulseping-osx-x64.tar.gz` | Intel Macs |

**Installation**

1. Download the right package from [GitHub Releases](https://github.com/Chathuranga97lj/pulseping/releases/latest).
2. Optionally, verify the checksum:

   ```sh
   shasum -a 256 -c pulseping-osx-arm64.tar.gz.sha256
   ```

3. Extract and install it for your user (no sudo; it goes to `~/.local/bin`):

   ```sh
   tar xzf pulseping-osx-arm64.tar.gz
   cd pulseping-osx-arm64
   ./install.sh
   ```

   To install the background service instead:

   ```sh
   ./install.sh --service
   ```

The command-line options and output are the same as on [Linux](#linux).

**Extras on macOS**

- **Automatic router detection:** reads the default gateway from macOS. If .NET can't see it, `pulseping` asks `route -n get default`.
- **Connection diagnosis:** when the connection drops, says whether the Mac lost its network, the router stopped answering, or the problem is beyond the router (ISP or mobile network).
- **Notifications:** `--notify` shows a Notification Center alert with a sound when the connection drops and comes back (on Linux it uses `notify-send`).
- **Keep the Mac awake** while logging:

  ```sh
  caffeinate -i pulseping 1.1.1.1 -m icmp --csv ~/ping.csv
  ```

- **Background monitoring:** `./install.sh --service` installs a launchd agent that starts at login, pings Cloudflare every 5 seconds in quiet mode with `--notify`, and logs drops, recoveries and a summary every 15 minutes to `~/Library/Logs/pulseping.log`. To also log every probe to CSV:

  ```sh
  CSV=~/Documents/pulseping.csv ./install.sh --service
  ```

**Wi-Fi considerations**

Router latency spikes of 20–100 ms over Wi-Fi can come from the Mac itself: AirDrop and Handoff briefly switch the Wi-Fi channel. Turn them off for a test if the router line looks spiky. The Windows Wi-Fi power-saving switch isn't available on macOS.

**Build from source (on a Mac):** install the [.NET 8 SDK](https://dot.net) and run:

```sh
./build-macos.sh                       # current architecture
./build-macos.sh osx-arm64 osx-x64     # both architectures
```

The script signs the program with `codesign` (ad hoc, no Apple Developer account needed).

---

## Quick Start

### Getting Started

1. Run `PulsePing.exe`.
2. Select a **Target**. Google is a good default.
3. If you use a Sri Lankan SIM or router, select your operator: Hutch, Dialog, SLT-Mobitel or Airtel.
4. Select a **Mode** and an **Interval**.
5. Press **Start**.
6. Close the main window whenever you like. PulsePing keeps monitoring from the system tray.

**Recommended intervals**

| Interval | Usage |
| --- | --- |
| 0.5 seconds | Gaming |
| 1 second | Turbo monitoring |
| 2–5 seconds | General, everyday monitoring |
| 10–60 seconds | Lightweight monitoring |

### Choosing a Probe Mode

| Mode | Recommended usage |
| --- | --- |
| **HTTP HEAD** | Websites and the built-in presets. Works on most networks, including behind proxies. |
| **ICMP Ping** | Classic ping and true round-trip times. Best for game servers, which usually use UDP. |
| **TCP Connect** | Servers that block ICMP but accept TCP connections on a port, such as `host:443`. |

### Custom URLs and Game Servers

1. Select **Custom URL 1**, **2** or **3**.
2. Enter a URL, hostname, IP address or `ip:port` in the box next to it.
3. Press **Enter**. Your custom target is saved automatically.

To find a game server's IP address, check the game's network statistics screen, or open **Resource Monitor** while playing and look at the game under *Network*.

### Understanding the Statistics

| Metric | Description |
| --- | --- |
| **Last** | Most recent probe latency |
| **Average** | Average latency |
| **P95** | 95% of probes were faster than this. It shows how bad the bad moments are, better than the average does |
| **Jitter** | Average change in latency between consecutive successful probes |
| **Spikes** | Probes above the spike threshold line on the graph |
| **Packet loss** | Percentage of failed probes |
| **Verdict** | **Stable**, **Spiky** or **Unstable**: a quick answer to "is now a good time to queue?" |
| **Diagnosis** | Whether trouble comes from your router/Wi-Fi or from the ISP, using the router probe |

### Mini View and Regions

The **Mini** button opens a compact, always-on-top overlay you can move anywhere on the desktop. It also shows over games running in *borderless* or *windowed* mode.

- **Double-click** it to open the main window.
- **Right-click** it to start or stop monitoring.
- **Close** it with its **×** button or the **Mini** button.

The **Regions** tool ranks the Valorant region estimates by latency, jitter and packet loss.

---

## Build from Source

The Windows application builds without Visual Studio or a separately installed .NET SDK: every Windows 10/11 PC already includes the C# compiler it uses.

### Windows Build

```bat
:: Clone the repository
git clone https://github.com/Chathuranga97lj/pulseping.git
cd pulseping

:: Build the application (output: dist\PulsePing.exe)
build.bat

:: Build and run the automated tests
test.bat
```

### Build the Installer

Install [Inno Setup 6](https://jrsoftware.org/isdl.php) (version 6.3 or later, free), then run:

```bat
build-installer.bat
```

The script builds the application, then `dist\PulsePing-<version>-setup.exe`. Without Inno Setup it still builds the application and says it skipped the installer.

### Alternative Build Method

Open `src/PulsePing/PulsePing.csproj` in Visual Studio or JetBrains Rider, or use the .NET CLI:

```sh
dotnet build src/PulsePing
```

> [!NOTE]
> The built-in compiler understands **C# 5 only**, so `$"..."` strings, `?.`, `=>` members, `nameof` and `out var` won't build. See [CONTRIBUTING.md](CONTRIBUTING.md).

### Linux and macOS Builds

| Build | Command | Requirements |
| --- | --- | --- |
| Linux command-line tool | `./build-linux.sh` | [.NET 8 SDK](https://dot.net) |
| macOS command-line tool | `./build-macos.sh` | A Mac and the .NET 8 SDK |
| macOS desktop app | `./build-macos-app.sh` | A Mac and the .NET 8 SDK |

---

## Command Line Interface

The Windows app can run one-off network probes for scripts, with no main window and no tray icon. It works while the desktop app is already running, and it doesn't read or change your settings.

### Usage

```text
PulsePing.exe --probe <target> [--mode http|icmp|tcp] [--count N] [--interval ms] [--timeout ms] [--adapter name]
```

### Available Options

| Option | Description | Default |
| --- | --- | --- |
| `--probe <target>` | URL, hostname or IP address to probe | Required |
| `--mode http\|icmp\|tcp` | HTTP HEAD, ICMP Ping, or TCP Connect to `host:port` (port 443 if none is given) | `http` |
| `--count N` | Number of probes (1–10000) | `4` |
| `--interval ms` | Time between probes (100–3600000 ms) | `1000` |
| `--timeout ms` | Time to wait for each probe (500–30000 ms) | `3000` |
| `--adapter name` | Network adapter to send the probes from | Automatic |
| `--help`, `/?` | Show the help | — |

`--adapter` accepts the adapter's name as shown in Windows (`Wi-Fi`, `Ethernet 2`), its description, its ID, or a unique part of its name. If none matches, PulsePing lists the connected adapters and exits with code `2`.

### Examples

```bat
:: ICMP monitoring
PulsePing.exe --probe 1.1.1.1 --mode icmp --count 5

:: HTTP monitoring
PulsePing.exe --probe example.com --count 10

:: TCP monitoring
PulsePing.exe --probe example.com --mode tcp --count 5

:: Send the probes from a specific network adapter
PulsePing.exe --probe 1.1.1.1 --adapter "Wi-Fi"

:: Save the output to a file
PulsePing.exe --probe example.com --count 10 > ping.txt
```

### Example Output

```text
Probing 1.1.1.1 (icmp), 4 probes:
10:15:01     8.0 ms  reply from 1.1.1.1
10:15:02     9.0 ms  reply from 1.1.1.1
10:15:03     FAILED  Timed out
10:15:06     8.0 ms  reply from 1.1.1.1

Sent 4, failed 1, loss 25.0 %
Min 8.0 ms, avg 8.3 ms, max 9.0 ms, jitter 1.0 ms
```

### Exit Codes

| Code | Meaning |
| --- | --- |
| `0` | All probes succeeded |
| `1` | At least one probe failed |
| `2` | Invalid arguments (the usage is printed) |

### Windows Shell Behaviour

`PulsePing.exe` is a Windows GUI application, so shells don't always wait for it to finish.

**Batch files** wait for it, so `%ERRORLEVEL%`, output redirection and pipes work as usual:

```bat
PulsePing.exe --probe example.com --count 3 > ping.txt
if errorlevel 1 echo Connection problem
```

**PowerShell** waits only when the output is piped to a cmdlet. Then `$LASTEXITCODE` is set:

```powershell
.\PulsePing.exe --probe 1.1.1.1 --mode icmp --count 3 | Out-Host
$lines = .\PulsePing.exe --probe example.com | Write-Output
.\PulsePing.exe --probe example.com | Out-File ping.txt
```

**An open Command Prompt** returns to the prompt straight away. Use `start /wait` to wait for it and set `%ERRORLEVEL%`:

```bat
start /wait PulsePing.exe --probe example.com
```

---

## How It Works

Each probe runs on a background thread on a fixed timer.

### 1. HTTP HEAD

Sends `HEAD <url>` over a reused keep-alive connection and times it until the response headers arrive. Any HTTP status, even 404, counts as a success, because the network path worked.

### 2. ICMP Ping

Sends a standard ICMP echo request and uses the reported round-trip time.

### 3. TCP Connect

Looks up the host, times the TCP handshake (SYN, SYN-ACK) to its port, and closes the connection straight away without sending data.

| Address format | Port used |
| --- | --- |
| `host:port` or `[IPv6]:port` | The given port |
| `https://` URL | 443 |
| `http://` URL | 80 |
| Host without a port | 443 |

- Built-in presets connect to their HTTPS port 443.
- If the host has several addresses (for example IPv6 and IPv4), each is tried in turn until one connects.
- A refused connection counts as a failure.
- Many online games use UDP, so a game server's port may not accept TCP at all. Use ICMP for those.

### 4. Router Monitoring

By default, PulsePing also pings your default gateway (router) alongside the target. This tells local problems apart from problems further out:

| Router | Target | Likely cause |
| --- | --- | --- |
| Fast and stable | Spikes or loss | Past your router: the ISP or the server |
| Slow or dropping replies | Spikes or loss | Your Wi-Fi or router |
| Fast and stable | Fast and stable | Everything is working normally |

The router is detected again when Windows reports a network change, or after 3 failed router probes. Router monitoring can be turned off with the `MonitorGateway` [setting](#settings).

### 5. Statistics and Recording

Each result goes into a rolling window of the last 120 samples, and the statistics come from that window:

- **Jitter:** the average change in latency between consecutive successful probes.
- **Packet loss:** the share of failed probes.
- **P95:** the 95th percentile latency.
- **Spikes:** probes above the spike threshold (80 ms by default).

Addresses are looked up through Windows for every probe. Windows caches DNS answers, so this costs nothing, and probes keep working after you switch Wi-Fi, connect a VPN or wake on another network.

### Why Keep-Alive Traffic Helps

| Where | Without steady traffic | With PulsePing |
| --- | --- | --- |
| **Wi-Fi adapter** | Power saving lets the adapter doze between packets, causing latency spikes | The adapter stays awake |
| **USB 4G/5G modem or hotspot** | The radio drops into an idle state and takes time to wake up | The radio stays connected |
| **Router or firewall** | NAT entries time out | NAT entries stay fresh |

Steady traffic doesn't raise your internet package speed or shorten the route to a server. It removes the wake-up delay and lag spikes after a connection has been idle.

### Wi-Fi Power Saving (Windows)

For the best results on Wi-Fi, also turn off the adapter's power saving: open the **Adapter** menu and select **Turn off Wi-Fi power saving**. It changes two settings:

| Setting | Change | Admin rights |
| --- | --- | --- |
| **Power Options** | *Wireless Adapter Settings → Power Saving Mode* is set to *Maximum Performance* in the active power plan, plugged in and on battery | Not needed |
| **Device Manager** | *Allow the computer to turn off this device to save power* (Wi-Fi adapter → *Power Management*) is unticked | Needed: Windows asks once with a UAC prompt |

If you decline the UAC prompt, only the power plan is changed.

The top line of that part of the menu shows what is still on, for example:

```text
Wi-Fi power saving: on (adapter)
```

**Restore Wi-Fi power saving** puts back the values from before PulsePing changed them (kept as `WifiPowerBackup` in `settings.ini`), and leaves alone anything you had already turned off yourself. On a PC without Wi-Fi, these items don't appear.

You can also change both by hand: in Device Manager, open your Wi-Fi adapter's *Properties*, then *Power Management*; in Power Options, open *Change advanced power settings*, then *Wireless Adapter Settings*.

---

## Settings

The Windows app saves its settings automatically in:

```text
%APPDATA%\PulsePing\settings.ini
```

You can also edit these keys by hand while PulsePing is closed.

### Configuration Reference

| Key | Description | Default |
| --- | --- | --- |
| `Adapter` | Network adapter to probe from (set with the **Adapter** button). Holds the adapter's ID; a name such as `Wi-Fi` also works. Empty means Automatic, and an adapter that isn't connected falls back to Automatic. | Empty |
| `WifiPowerBackup` | What **Restore Wi-Fi power saving** puts back: the power plan's GUID, its previous Power Saving Mode values, and the adapters PulsePing changed. Empty means nothing to restore. Don't edit it by hand. | Empty |
| `SpikeThresholdMs` | Latency (20–2000 ms) above which a probe counts as a spike. Has no button in the window yet. | `80` |
| `MonitorGateway` | `1` pings the router alongside the target; `0` turns it off. | `1` |
| `Language` | `en`, `si` (Sinhala) or `ta` (Tamil), set with the **Language** button. Takes effect after a restart. | `en` |

### Theme Configuration

The **Theme** button saves one of these values:

| Value | Theme |
| --- | --- |
| `System` | Follows Windows' light/dark app mode |
| `Light` | Light theme |
| `Dark` | Dark theme |

Any other value means `System`.

---

## Project Structure

```text
pulseping/
├── build.bat                   One-click Windows build (compiler built into Windows)
├── test.bat                    Builds and runs the automated tests
├── build-installer.bat         Builds the app, then the installer (needs Inno Setup 6)
├── build-linux.sh              Linux packages (needs the .NET 8 SDK)
├── build-macos.sh              macOS command-line packages (needs a Mac)
├── build-macos-app.sh          macOS desktop app .dmg and .zip (needs a Mac)
│
├── src/
│   ├── PulsePing/              Windows app (.NET Framework 4.x, C# 5)
│   │   ├── Controls/           Custom themed controls (graph, tiles, buttons, menus)
│   │   ├── Properties/         Version number
│   │   ├── Resources/          App icon
│   │   ├── app.manifest        DPI awareness, runs without admin rights
│   │   └── PulsePing.csproj
│   ├── PulsePing.Linux/        pulseping command for Linux and macOS (.NET 8)
│   └── PulsePing.Mac/          macOS desktop app (.NET 8 + Avalonia)
│
├── linux/                      install.sh, systemd user service, README.txt
├── macos/                      install.sh, launchd agent, README.txt
├── installer/                  Inno Setup script and release code signing
├── winget/                     winget manifest templates
├── tests/                      Automated tests (no test framework needed)
├── docs/                       Website, screenshot, user guides, signing and winget docs
├── .github/workflows/          CI builds, tests and releases
│
├── SECURITY.md
├── CONTRIBUTING.md
├── LICENSE
└── README.md
```

### Windows App Source Files

| File | Responsibility |
| --- | --- |
| `Program.cs` | Entry point, single-instance guard, `--minimized` switch |
| `CommandLine.cs` | Command-line mode (`--probe`) for scripts |
| `MainForm.cs` | Main window, tray icon, scheduling, router probe, sleep/wake |
| `MiniForm.cs` | Always-on-top Mini View |
| `RegionCheckForm.cs` | Valorant region estimate ranking |
| `StatsCalculator.cs` | P95, spikes, jitter, loss, verdict and router-vs-ISP diagnosis |
| `Prober.cs` | HTTP HEAD, ICMP and TCP Connect probes and timing |
| `NetAdapter.cs` | Network adapters to probe from (Adapter setting, `--adapter`) |
| `WifiPower.cs` | Turn off / restore Wi-Fi power saving |
| `AppSettings.cs` | Settings in `%APPDATA%\PulsePing\settings.ini` |
| `StartupHelper.cs` | "Start with Windows" (HKCU Run key), repaired if the `.exe` moves |
| `ErrorReporter.cs` | Writes unexpected errors to `%APPDATA%\PulsePing\error.log` |
| `TargetPreset.cs` | Built-in target presets (edit here to add more) |
| `Theme.cs` | Light/dark palettes, fonts, drawing helpers, themed title bar |
| `LogEntry.cs` | Log line model |

### Linux and macOS Source Files

| File | Responsibility |
| --- | --- |
| `PulsePing.Linux/Program.cs` | The `pulseping` command: probe loop, router probe, output, signals, notifications |
| `PulsePing.Linux/LinuxCli.cs` | Its options, presets, output text and parsers (tested on Windows too) |
| `PulsePing.Mac/App.cs` | The Mac app: settings, engine events, menu bar icon, windows |
| `PulsePing.Mac/MainWindow.cs` | Main window: target, mode, interval, status, stat tiles, graph, log, options |
| `PulsePing.Mac/LatencyGraph.cs` | The live latency graph |
| `PulsePing.Mac/MiniWindow.cs` | The always-on-top Mini View |
| `PulsePing.Mac/PingMonitor.cs` | The probe loop on a background thread |
| `PulsePing.Mac/MacSystem.cs` | Router detection, notifications, start at login, keeping the Mac awake |
| `PulsePing.Mac/MacSettings.cs` | Settings saved as JSON in `~/Library/Application Support/PulsePing` |

The Linux/macOS command shares the Windows app's `Prober`, `StatsCalculator`, `NetAdapter` and `TargetPreset`. The macOS desktop app also shares its probes, statistics, presets and translations.

### Build and Release Infrastructure

| File | Responsibility |
| --- | --- |
| `installer/PulsePing.iss` | The per-user installer (Inno Setup script) |
| `installer/sign.ps1` | Release code signing (Azure Artifact Signing or a PFX), skipped without secrets |
| `winget/` | winget manifest templates and `update-manifests.ps1` |
| `docs/signing.md` | How to set up code signing for releases |
| `docs/winget.md` | How to submit a release to winget |
| `docs/index.html` | Project website (GitHub Pages, served from `/docs`) |
| `.github/workflows/build.yml` | CI: Windows build, tests and installer; Linux and macOS builds and smoke tests; signs (when set up) and publishes releases on `v*` tags |

---

## Roadmap

PulsePing is actively developed. Contributions, bug reports and feature suggestions are welcome.

### Completed

- [x] Global and Sri Lankan operator target presets
- [x] Three saved custom URLs
- [x] Quick target switching from the system tray
- [x] Automatic probe restart when changing targets
- [x] ICMP support for `host:port` addresses (the port is ignored)
- [x] Proxy and gateway errors (HTTP 502, 504 and 407) counted as failed probes
- [x] Automatic repair of the Start with Windows entry when the `.exe` moves
- [x] Expected failures ignored for a short time after the PC wakes from sleep
- [x] Automated tests, run on every build
- [x] TCP Connect probe mode
- [x] Gaming stability statistics (P95 and spikes)
- [x] Router-versus-ISP diagnosis
- [x] CSV activity log export
- [x] Always-on-top Mini View
- [x] Command-line mode for scripts
- [x] Light and dark themes
- [x] Network adapter selection
- [x] One-click Wi-Fi power-saving controls
- [x] Linux command-line version with a systemd service
- [x] Sinhala and Tamil translations
- [x] macOS command-line version with a launchd agent and notifications
- [x] macOS desktop application
- [x] Per-user Windows installer (no admin rights)

### Planned

- [ ] Monitor multiple targets at once and compare them
- [ ] Automatically detect the current mobile operator and pick its preset
- [ ] More carrier presets for other countries
- [ ] winget package and code-signed releases
- [ ] Notarized macOS application

The release pipeline is already set up for code signing and winget; it needs a signing account and a winget submission. macOS notarization needs an Apple Developer account.

---

## FAQ

<details>
<summary><strong>Can PulsePing get me banned in online games?</strong></summary>

<br>

Very unlikely. Anti-cheat systems such as Vanguard, BattlEye and Easy Anti-Cheat look for programs that read or change a game's memory, inject code, install drivers or tamper with game traffic.

PulsePing does none of these. It never touches the game, runs without administrator rights, and only sends its own small requests, like a browser tab in the background. The project is open source, so you can check the code yourself.

</details>

<details>
<summary><strong>Are the Valorant region numbers my real in-game ping?</strong></summary>

<br>

No, they're estimates. PulsePing measures latency to Amazon (AWS) data centres in the cities where Valorant has servers. Riot routes game traffic over its own network, so your in-game ping can differ.

They're still useful for comparing regions and spotting a bad connection before you queue.

</details>

<details>
<summary><strong>Is PulsePing a VPN or a speed booster?</strong></summary>

<br>

Neither. It doesn't hide your IP address, unblock websites, give free data or raise your download speed above your package, and your traffic goes the same way as before.

What it removes is the wake-up delay and the lag spikes after your connection has been idle for a few seconds. It works alongside a VPN, and can show how stable the VPN connection is.

</details>

<details>
<summary><strong>Does it lower my ping to the game server?</strong></summary>

<br>

No. It stops your connection from going idle, which prevents sudden lag spikes. It can't shorten the route to a server.

</details>

<details>
<summary><strong>Does it work with a VPN?</strong></summary>

<br>

Yes, and it doesn't add lag: each probe is under 1 KB.

With a VPN on, the latency shown includes the VPN detour, and the Sri Lankan carrier presets lose their point because traffic leaves the country through the VPN first. Use Google or Cloudflare with HTTP HEAD mode instead. Steady traffic can also keep some VPNs from stalling when idle.

</details>

<details>
<summary><strong>Windows SmartScreen warns me about the executable. Why?</strong></summary>

<br>

Releases aren't code-signed yet. The release pipeline is ready for it; see [docs/signing.md](docs/signing.md).

Select **More info → Run anyway**, or build the application yourself with `build.bat`.

</details>

<details>
<summary><strong>What does PulsePing send, and what does it store?</strong></summary>

<br>

It sends only the probes you see in the log:

- HTTP HEAD requests, ICMP pings or TCP connections to the target you chose.
- ICMP pings to your own router.

No data, no analytics, no telemetry and no update checks.

It stores only:

- Its settings, in `%APPDATA%\PulsePing\settings.ini`.
- An error log, if something goes wrong.
- CSV files, when you export one.

Nothing leaves your PC except the probes.

</details>

<details>
<summary><strong>Why does PulsePing sign in to my company's proxy?</strong></summary>

<br>

If your network uses a proxy that requires sign-in (common at work), PulsePing answers the proxy's sign-in request with your Windows account, the same way Edge and Chrome do.

Windows handles this securely (your password is never sent), and it only happens with the proxy configured in Windows, never with the target websites.

</details>

<details>
<summary><strong>Something went wrong. Where are the logs?</strong></summary>

<br>

Unexpected errors are saved to:

```text
%APPDATA%\PulsePing\error.log
```

Please attach that file when you [open an issue](../../issues).

</details>

---

## Credits

PulsePing is an independent open-source project, made possible by its contributors and community feedback.

### Inspiration

Inspired by **[Z Pinger: Network Stabilizer](https://play.google.com/store/apps/details?id=com.zentix.zpinger)** for Android by ZentixTeam, including the idea of carrier presets. PulsePing is an independent project and isn't affiliated with Z Pinger.

### Contributors

| Contributor | Contributions |
| --- | --- |
| **[Pulitha Mohotti](https://github.com/i12hacku)** | Probe and statistics fixes, the modern UI, TCP Connect mode, command-line mode, the light theme, the network adapter picker, the v1.3 UI polish, the Wi-Fi power saving switch, the project website and its Download section, the Windows installer, the code signing pipeline and the winget manifests |
| **[Kaveesha Nirooshan](https://github.com/knirooshan)** | Gaming statistics, router-versus-ISP diagnosis, Valorant region check, Mini View and CSV export |
| **[Umesh Tharuka](https://github.com/umeshtharukaofficial)** | Sinhala and Tamil translations and the Language menu |
| **[Chiran Pathirana](https://github.com/chiranpathirana)** | PulsePing for Mac (the desktop app and the macOS `pulseping` command), desktop notifications and the loss-cause messages |

See everyone who has contributed code on the [contributors page](../../graphs/contributors). A special thank you to everyone who reported bugs, suggested improvements and helped make PulsePing better!

---

## Security

PulsePing is designed to run with minimal privileges:

- Runs without administrator rights. Only **Turn off / Restore Wi-Fi power saving** asks for them, for the Device Manager setting.
- Never disables HTTPS certificate checks.
- Lets Windows choose the TLS version.
- CI builds run with read-only access to the repository. Only the job that publishes a release can write, and only for release tags.
- GitHub Actions are pinned to exact versions.
- Every release publishes SHA-256 checksums.

To report a security problem, please read [SECURITY.md](SECURITY.md).

---

## Contributing

Contributions are welcome! Whether you want to report a bug, suggest a feature, improve the documentation or contribute code, your help is appreciated.

- **Bug reports and feature requests:** [GitHub Issues](../../issues)
- **Contribution guidelines:** [CONTRIBUTING.md](CONTRIBUTING.md)

Please read the contribution guidelines before opening a pull request.

---

## License

PulsePing is released under the [MIT License](LICENSE). You're free to use, modify and distribute it under the terms of the license.

---

<p align="center">
  <strong>PulsePing</strong>
  <br>
  Keep your connection alive. Stay connected.
  <br><br>
  <a href="https://github.com/Chathuranga97lj/pulseping">GitHub Repository</a> ·
  <a href="https://chathuranga97lj.github.io/pulseping/">Official Website</a> ·
  <a href="https://github.com/Chathuranga97lj/pulseping/releases/latest">Latest Release</a> ·
  <a href="#table-of-contents">Back to top ↑</a>
</p>
