# PulsePing

**A lightweight network keep-alive and latency monitor for Windows and macOS, with a command-line version for Linux and macOS.**

🌐 **Website:** [chathuranga97lj.github.io/pulseping](https://chathuranga97lj.github.io/pulseping/) · ⬇️ **Download:** [latest release](https://github.com/Chathuranga97lj/pulseping/releases/latest)

PulsePing sends one tiny request to a server every few seconds. This keeps your connection from going idle and shows you how healthy it is in real time: latency, jitter, packet loss and drop-outs.

It was inspired by mobile "network stabilizer" apps, which keep a phone's 4G/5G radio awake, and brings the same idea to the PC.

![PulsePing screenshot](docs/screenshot.png)

**User guide:** [English](docs/USER_GUIDE.md) · [සිංහල (Sinhala)](docs/USER_GUIDE.si.md): every feature, recommended settings, and answers to common questions.

## Features

- **Three probe modes**
  - **HTTP HEAD**: asks a web server for headers only (under 1 KB per probe). Works on every network.
  - **ICMP Ping**: classic ping with true round-trip times. Some networks block it.
  - **TCP Connect**: times a TCP handshake to `host:port` (port 443 if none is given) and closes it at once, without sending data. Use it for game servers and hosts that block ping.
- **Target presets** with one click:
  - **Global**: Google, Cloudflare (1.1.1.1), Google DNS (8.8.8.8), YouTube, Fast.com
  - **Valorant regions (estimate)**: AWS Mumbai, Singapore, Bahrain, Hong Kong, Tokyo and Frankfurt, plus a **Regions** tool that ranks them by latency, jitter and loss before you queue. These ping Amazon (AWS) data centres in the cities where Valorant has servers, not Riot's own game servers. Riot routes game traffic over its own network, so your in-game ping can differ.
  - **Sri Lankan operators**: Hutch, Dialog, SLT-Mobitel, Airtel. Pick your SIM's or router's operator so the probes stay inside its network.
  - **Custom URL 1-3**: save your own URLs, IPs or game servers.
- **Router vs. ISP diagnosis**: pings your router alongside the target and graphs both, so you can tell Wi-Fi/router spikes apart from ISP problems. The router is detected again automatically when you switch networks.
- **Choose the network adapter**: the **Adapter** button in the header sends every probe (and the router probe) through one adapter, for example Wi-Fi while Ethernet or a VPN is also connected. It lists the adapters that are connected and have an address, plus **Automatic** (the default: Windows picks, as before). HTTP, TCP and ICMP probes all go out from that adapter's IPv4 or IPv6 address, and the router probe uses that adapter's router. If the chosen adapter is unplugged, PulsePing says so once in the log, uses Automatic meanwhile, and goes back to it when it reconnects.
- **One-click Wi-Fi power saving off**: the **Adapter** menu shows whether Wi-Fi power saving is on and has **Turn off Wi-Fi power saving** and **Restore Wi-Fi power saving**. See the [Wi-Fi tip](#how-it-works) below.
- **Quick target switch** from the tray menu. Changing the target while running restarts the probes automatically.
- **Adjustable interval**: 0.5 s (Gaming), 1 s (Turbo), 2, 5, 10, 15, 30 or 60 seconds.
- **Live gaming stats** over the last 120 probes: last, average, P95 latency, jitter, spike count, packet loss, and a live **STABLE / SPIKY / UNSTABLE** queue verdict.
- **Live graph**, with a spike threshold line, optional router overlay, and failed probes marked in red.
- **Always-on-top Mini View**: compact draggable overlay with ping, target, jitter, loss, router ping, and a live sparkline.
- **Activity log** with **Copy**, **Export CSV** and **Clear** buttons. Probes that had to open a new connection (and are therefore slower) are marked, so they aren't mistaken for lag.
- **English, Sinhala and Tamil**: pick from the **Language** button in the header. Labels without a translation stay in English.
- **Light and dark themes**: follows Windows' light/dark app mode by default, or pick Light or Dark from the **Theme** button. Switches at once, no restart; the title bar, menus, Mini View and graph follow along.
- **System tray**: keeps running when you close the window. The icon turns green when probes succeed and red when they fail.
- **Alerts** when 3 probes in a row fail, and again when the connection comes back.
- **Start with Windows**: opens minimized to the tray and starts pinging automatically.
- **Keep PC awake** (optional) while pinging.
- **Command line mode** for scripts: run a few probes with no window and get a summary and an exit code. See [Command line](#command-line).
- **Tiny and portable**: a single `.exe` under 200 KB. No runtime to install, no telemetry. Run it from anywhere, or use the optional per-user installer.

## Download

From the [Releases](../../releases) page (or the [website](https://chathuranga97lj.github.io/pulseping/)), get either:

- **`PulsePing-<version>-setup.exe`**, the installer: installs PulsePing for your Windows user only, with no admin rights, to `%LOCALAPPDATA%\Programs\PulsePing`, and adds a Start menu shortcut and an entry in **Settings → Apps** to uninstall it. Uninstalling also removes "Start with Windows" and asks before deleting your settings.
- **`PulsePing.exe`**, the portable app: save it anywhere and run it. Nothing is installed.

Both are the same app and use the same settings (`%APPDATA%\PulsePing\settings.ini`). If Windows SmartScreen warns you because a release isn't code-signed, click **More info**, then **Run anyway**.

**Check your download (optional):** each release lists the SHA-256 checksums of `PulsePing.exe` and the installer, and also attaches them as `.sha256` files. In the folder where you saved the file, run:

```bat
certutil -hashfile PulsePing.exe SHA256
```

If the result matches the checksum on the release page, your file is exactly the one GitHub built from this source code.

On a Mac? Get the [PulsePing app](#the-pulseping-app) (a .dmg) or the [`pulseping` command](#the-pulseping-command). On Linux, see [Linux](#linux) for the `pulseping` command.

## Linux

PulsePing for Linux is a terminal command, `pulseping`, with the same probes, stats and router-vs-ISP diagnosis as the Windows app. It's one self-contained file, so you don't need .NET or Mono.

1. From the [Releases](../../releases) page, download `pulseping-linux-x64.tar.gz` for most PCs, or `pulseping-linux-arm64.tar.gz` for a Raspberry Pi or other ARM board.
2. Optional: check it with `sha256sum -c pulseping-linux-x64.tar.gz.sha256`.
3. Unpack and install it for your user (no sudo; it goes to `~/.local/bin`):

```sh
tar xzf pulseping-linux-x64.tar.gz
cd pulseping-linux-x64
./install.sh              # or ./install.sh --service to keep it running in the background
```

```text
pulseping                        Google, HTTP HEAD every 5 s, until Ctrl+C
pulseping 1.1.1.1 -m icmp        ping Cloudflare (least data)
pulseping hutch -m tcp -i 1      Hutch's network, every second
pulseping -q --csv ~/ping.csv    quiet keep-alive with a CSV log
pulseping --list                 all the presets
```

Each probe prints one line, with the router's ping alongside. Every 12 probes it prints the rolling stats (average, P95, jitter, spikes, loss), the Stable / Spiky / Unstable verdict and the diagnosis. Ctrl+C prints a summary. Options are like `ping`'s: `-i` and `-W` take **seconds** (the Windows `--probe` mode takes milliseconds).

**In the background:** `./install.sh --service` installs a systemd user service that starts at login and pings Cloudflare every 5 s in quiet mode (`-q`). Quiet mode logs only drops, recoveries and a summary every 15 minutes. Read them with `journalctl --user -u pulseping -f`, and change the target or interval with `systemctl --user edit pulseping`.

**Wi-Fi power saving** causes lag spikes on Linux too. `sudo iw dev wlan0 set power_save off` turns it off until the next reboot. With NetworkManager, put `[connection]` and `wifi.powersave = 2` in `/etc/NetworkManager/conf.d/wifi-powersave-off.conf` to keep it off. The `README.txt` in the download has the details.

**Build it yourself:** install the [.NET 8 SDK](https://dot.net) and run `./build-linux.sh`.

## macOS

### The PulsePing app

PulsePing for Mac is a window app with the same probes, live graph, stat tiles, Stable / Spiky / Unstable verdict and router-vs-ISP diagnosis as the Windows app. It runs on macOS 12 or later, on Apple Silicon and Intel Macs, and needs no .NET.

1. From the [Releases](../../releases) page, download `PulsePing-<version>-macOS-arm64.dmg` for Apple Silicon (M1 and later) or `-x64.dmg` for an Intel Mac.
2. Open the .dmg and drag **PulsePing** to **Applications**.
3. The app is signed but not notarized (that needs a paid Apple Developer account), so macOS blocks it the first time:
   - **macOS 15 (Sequoia) or later:** open PulsePing once and close the warning, then go to **System Settings → Privacy & Security**, scroll down and click **Open Anyway**.
   - **macOS 12 to 14:** right-click PulsePing, choose **Open**, then **Open** again.

   After that it opens normally. (Or, in Terminal: `xattr -dr com.apple.quarantine /Applications/PulsePing.app`.)

What's in it:

- **Target, Mode and Interval** like the Windows app (presets for Google, Cloudflare, the Sri Lankan operators and more, or type any URL, host, IP or `host:port`), and **Start / Stop**. Changing them while running restarts at once.
- **Live graph** of the last 120 probes: the target in green with spikes marked, the router in grey, failed probes in red and the spike limit dashed.
- **Stat tiles** (last, average, P95, jitter, spikes, loss, router) and the diagnosis line, e.g. *Router is clean - spikes are on your ISP*.
- **Menu bar icon** that turns green, orange or red with the connection, with Start/Stop, Mini view and Quit. Closing the window keeps PulsePing running there (turn off *Close to menu bar* to quit instead).
- **Mini view**: a small always-on-top window with the current latency and verdict.
- **Notifications** when the connection drops and comes back, saying whether Wi-Fi, the router or the ISP is the problem.
- **Activity log** with Copy, Clear and **Export CSV** (the same columns as `pulseping --csv`).
- **Keep Mac awake while running**, **Start pinging when the app opens**, **Start at login** (opens in the menu bar), **English / සිංහල / தமிழ்**, and **System / Light / Dark** theme. Settings are saved in `~/Library/Application Support/PulsePing/settings.json`.

**Build it yourself (on a Mac):** install the [.NET 8 SDK](https://dot.net) and run `./build-macos-app.sh` (or `./build-macos-app.sh osx-arm64 osx-x64`). It makes `dist/macos-app/PulsePing.app` plus a .dmg and .zip per CPU type, signed ad hoc.

### The `pulseping` command

The same `pulseping` command runs on macOS 12 or later, on Apple Silicon (M1 and later) and Intel Macs. It's one self-contained, ad-hoc signed file, so you don't need .NET.

1. From the [Releases](../../releases) page, download `pulseping-osx-arm64.tar.gz` for Apple Silicon, or `pulseping-osx-x64.tar.gz` for an Intel Mac.
2. Optional: check it with `shasum -a 256 -c pulseping-osx-arm64.tar.gz.sha256`.
3. Unpack and install it for your user (no sudo; it goes to `~/.local/bin`):

```sh
tar xzf pulseping-osx-arm64.tar.gz
cd pulseping-osx-arm64
./install.sh              # or ./install.sh --service to keep it running in the background
```

The options and output are the same as on Linux. Some extras that help on a Mac:

- **Router found automatically:** the router (default gateway) is read from macOS; if .NET can't see it, `pulseping` asks `route -n get default`.
- **What dropped:** when the connection is lost, the message says whether the Mac lost its network (Wi-Fi or cable disconnected), the router stopped answering, or the router answers and the problem is the ISP or mobile network.
- **`--notify`** shows a Notification Center alert with a sound when the connection drops and when it comes back (on Linux it uses `notify-send`).
- **Keep the Mac awake** while logging: `caffeinate -i pulseping 1.1.1.1 -m icmp --csv ~/ping.csv`.
- **In the background:** `./install.sh --service` installs a launchd agent that starts at login, pings Cloudflare every 5 s in quiet mode with `--notify`, and writes drops, recoveries and a summary every 15 minutes to `~/Library/Logs/pulseping.log`. To also log every probe, add a CSV file: `CSV=~/Documents/pulseping.csv ./install.sh --service`.
- **Router spikes of 20-100 ms** over Wi-Fi can come from the Mac itself: AirDrop and Handoff briefly switch the Wi-Fi channel. Turn them off for a test if the router line looks spiky.
- The Windows app's Wi-Fi power saving switch has no macOS version.

**Build it yourself (on a Mac):** install the [.NET 8 SDK](https://dot.net) and run `./build-macos.sh` (or `./build-macos.sh osx-arm64 osx-x64` for both). It signs the program with `codesign` (ad hoc, no Apple account needed).

## Quick start

1. Run `PulsePing.exe`.
2. Pick a **Target**. Google is a good default. If you use a Sri Lankan SIM or router, pick your operator (Hutch, Dialog, SLT-Mobitel or Airtel).
3. Pick a **Mode** and an **Interval** (5 s is fine for everyday use, 0.5-1 s while gaming), then press **Start**.
4. Close the window: PulsePing keeps running in the system tray. The tray icon is green while probes succeed and red when they fail.

**Which mode should I use?**

| Mode | Use it for |
| --- | --- |
| **HTTP HEAD** | Websites and the built-in presets. Works on every network, including behind proxies. |
| **ICMP Ping** | Classic ping and true round-trip times. Best for game servers, which usually use UDP. |
| **TCP Connect** | Servers that block ping but accept connections on a port, such as `host:443`. |

**Custom URLs and game servers:** choose **Custom URL 1**, **2** or **3**, type an address in the box next to it (a URL, host name, IP, or `ip:port`) and press **Enter**. It's saved automatically. To find a game server's IP, check the game's network stats screen, or open **Resource Monitor** while playing and look at the game under *Network*.

**Reading the stats:**
- **P95**: 95% of probes were faster than this. It shows how bad the bad moments are, better than the average does.
- **Spikes**: probes noticeably slower than usual (above the spike threshold line on the graph).
- **Verdict pill**: **Stable**, **Spiky** or **Unstable**, a quick answer to "is now a good time to queue?"
- **Diagnosis line**: says whether trouble is coming from your router/Wi-Fi or from the ISP, using the router probe.

**Mini** opens a small always-on-top overlay you can drag anywhere (it shows over games running in *borderless* or *windowed* mode). Double-click it to open the main window, right-click it to start or stop pinging, and close it with its **×** or the **Mini** button. **Regions** ranks the Valorant region estimates by latency, jitter and loss.

## Build from source

You don't need Visual Studio or the .NET SDK. Every Windows 10/11 PC already includes the C# compiler this uses.

```bat
git clone <this repo>
cd pulseping
build.bat
```

The app is written to `dist\PulsePing.exe`. Run `test.bat` to build and run the automated tests.

**The installer:** install [Inno Setup 6](https://jrsoftware.org/isdl.php) (6.3 or later, free) and run `build-installer.bat`. It builds the app, then `dist\PulsePing-<version>-setup.exe`. Without Inno Setup it builds only the app and says it skipped the installer.

**Alternative:** open `src/PulsePing/PulsePing.csproj` in Visual Studio or Rider, or run `dotnet build src/PulsePing`.

## Command line

Run one-off probes from a script, with no window and no tray icon. This works while the tray app is running, and it doesn't read or change your settings.

```
PulsePing.exe --probe <target> [--mode http|icmp|tcp] [--count N] [--interval ms] [--timeout ms] [--adapter name]
```

| Option | Meaning | Default |
| --- | --- | --- |
| `--probe <target>` | URL, host name or IP address to probe | required |
| `--mode http\|icmp\|tcp` | HTTP HEAD, ICMP ping, or TCP connect to `host:port` (port 443 if none is given) | `http` |
| `--count N` | Number of probes (1-10000) | `4` |
| `--interval ms` | Time between probes (100-3600000) | `1000` |
| `--timeout ms` | Time to wait for each probe (500-30000) | `3000` |
| `--adapter name` | Send the probes from this network adapter: its name as shown in Windows (`Wi-Fi`, `Ethernet 2`), its description, its Id, or a unique part of its name. If none matches, the connected adapters are listed and the exit code is 2 | Automatic |
| `--help`, `/?` | Show the help | |

It prints one line per probe, then a summary:

```
Probing 1.1.1.1 (icmp), 4 probes:
10:15:01     8.0 ms  reply from 1.1.1.1
10:15:02     9.0 ms  reply from 1.1.1.1
10:15:03     FAILED  Timed out
10:15:06     8.0 ms  reply from 1.1.1.1

Sent 4, failed 1, loss 25.0 %
Min 8.0 ms, avg 8.3 ms, max 9.0 ms, jitter 1.0 ms
```

**Exit codes:** `0` all probes succeeded, `1` at least one probe failed, `2` bad arguments (the usage is printed).

PulsePing.exe is a window app, so Windows shells don't always wait for it:

- **Batch files** wait for it, so `%ERRORLEVEL%`, `> file` and `|` work as usual:
  ```bat
  PulsePing.exe --probe example.com --count 3 > ping.txt
  if errorlevel 1 echo Connection problem
  ```
- **PowerShell** waits only when the output is piped to a cmdlet. Then `$LASTEXITCODE` is set:
  ```powershell
  .\PulsePing.exe --probe 1.1.1.1 --mode icmp --count 3 | Out-Host
  $lines = .\PulsePing.exe --probe example.com | Write-Output
  .\PulsePing.exe --probe example.com | Out-File ping.txt
  ```
- **An open cmd window** returns to the prompt straight away. Use `start /wait PulsePing.exe --probe ...` to wait for it and set `%ERRORLEVEL%`.

## How it works

Each probe runs on a background thread on a fixed timer:

1. **HTTP mode:** sends `HEAD <url>` over a reused keep-alive connection and times it until the response headers arrive. Any HTTP status, even 404, counts as success, because the network path worked.
2. **ICMP mode:** sends a standard echo request and uses the reported round-trip time.
3. **TCP mode:** looks up the host, then times the TCP handshake (SYN, SYN-ACK) to its port and closes the connection straight away. The port comes from `host:port`, `[IPv6]:port` or a URL (443 for `https://`, 80 for `http://`); without one, 443 is used. Presets connect to their HTTPS port 443. If the host has several addresses (for example IPv6 and IPv4), each is tried in turn until one connects. A refused connection counts as a failure. Many online games use UDP, so a game server's port may not accept TCP at all; use ICMP for those.
4. **Router probe** (optional, on by default): at the same time, an ICMP ping goes to your default gateway (router). If the router answers quickly while the target spikes, the problem is past your router (ISP or server); if the router itself is slow or drops replies, it's your Wi-Fi or router. The router is detected again when Windows reports a network change, or after 3 failed router probes.
5. **Recording:** the result goes into a rolling window of 120 samples. Stats come from that window:
   - **Jitter** is the average change in latency between consecutive successful probes.
   - **Loss** is the share of failed probes.
   - **P95** is the 95th percentile latency, and **spikes** are probes above the spike threshold (80 ms by default).

Addresses are looked up through Windows for every probe. Windows caches DNS answers, so this costs nothing, and probes keep working after you switch Wi-Fi, connect a VPN or wake on another network.

Steady traffic helps in a few ways:

- **Wi-Fi power saving:** stops the adapter from dozing between packets, which causes latency spikes.
- **USB 4G/5G modems and phone hotspots:** stops the radio from dropping into its idle state.
- **Routers and firewalls:** keeps NAT entries from timing out.

**Tip:** for the best results on Wi-Fi, also turn off the adapter's power saving. Open the **Adapter** menu and click **Turn off Wi-Fi power saving**. It changes two settings:

- **Power Options:** *Wireless Adapter Settings* > *Power Saving Mode* is set to *Maximum Performance* in the active power plan, both plugged in and on battery. This needs no admin rights.
- **Device Manager:** *Allow the computer to turn off this device to save power* (on the Wi-Fi adapter's *Power Management* tab) is unticked. This needs admin rights, so Windows asks once (a UAC prompt) and PulsePing makes just this change as administrator. If you say No, only the power plan is changed.

The top line of that part of the menu shows what is still on, for example *Wi-Fi power saving: on (adapter)*. **Restore Wi-Fi power saving** puts back the values from before PulsePing changed them (they're kept as `WifiPowerBackup` in `settings.ini`), and leaves alone anything you had already turned off yourself. On a PC without Wi-Fi these items don't appear.

You can also change both by hand: in Device Manager, open your Wi-Fi adapter's *Properties*, then *Power Management*; in Power Options, open *Change advanced power settings*, then *Wireless Adapter Settings*.

## Settings

Settings are saved automatically in `%APPDATA%\PulsePing\settings.ini`. You can also edit these keys there while PulsePing is closed (`SpikeThresholdMs` has no button in the window yet):

| Key | Meaning | Default |
| --- | --- | --- |
| `Adapter` | Network adapter to probe from (set with the **Adapter** button). Empty means Automatic. It holds the adapter's Id; a name such as `Wi-Fi` also works. An adapter that isn't connected falls back to Automatic | empty |
| `WifiPowerBackup` | What **Restore Wi-Fi power saving** puts back, written by **Turn off Wi-Fi power saving**: the power plan's GUID, its two Power Saving Mode values before the change, and the Wi-Fi adapters whose Device Manager box PulsePing unticked. Empty means nothing to restore. Don't edit it by hand | empty |
| `SpikeThresholdMs` | Latency (20-2000 ms) above which a probe counts as a spike | `80` |
| `MonitorGateway` | `1` to ping the router alongside the target, `0` to turn it off | `1` |
| `Language` | `en`, `si` (Sinhala) or `ta` (Tamil), set with the **Language** button. Takes effect after a restart | `en` |

The window's **Theme** button saves `Theme=System`, `Light` or `Dark`. Any other value means `System`.

## Project structure

```
build.bat                      One-click build (uses the compiler built into Windows)
test.bat                       Builds and runs the automated tests
src/PulsePing/
  Program.cs                   Entry point, single-instance guard, --minimized switch
  CommandLine.cs               Command line mode (--probe) for scripts
  MainForm.cs                  Main window, tray icon, scheduling, router probe, sleep/wake
  MiniForm.cs                  Always-on-top mini overlay
  RegionCheckForm.cs           Valorant region estimate ranking
  StatsCalculator.cs           P95, spikes, jitter, loss, verdict and router-vs-ISP diagnosis
  Prober.cs                    HTTP HEAD / ICMP / TCP connect probe and timing
  NetAdapter.cs                Network adapters to probe from (Adapter setting, --adapter)
  WifiPower.cs                 Turn off / restore Wi-Fi power saving (power plan and Device Manager)
  AppSettings.cs               Settings in %APPDATA%\PulsePing\settings.ini
  StartupHelper.cs             "Start with Windows" (HKCU Run key), repaired if the .exe moves
  ErrorReporter.cs             Writes unexpected errors to %APPDATA%\PulsePing\error.log
  TargetPreset.cs              Built-in target presets (edit here to add more)
  Theme.cs                     Light/dark palettes, fonts, drawing helpers, themed title bar
  LogEntry.cs                  Log line model
  Controls/                    Custom themed controls: LatencyGraph, MetricStrip, StatTile, Card,
                               StatusPill, FlatButton, DarkComboBox, DarkCheckBox, DarkMenuRenderer
  Properties/AssemblyInfo.cs   Version number
  Resources/app.ico            App icon
  app.manifest                 DPI awareness, runs without admin rights
  PulsePing.csproj             For Visual Studio / dotnet build
src/PulsePing.Linux/
  Program.cs                   The Linux/macOS pulseping command: probe loop, router probe, output,
                               signals, notifications
  LinuxCli.cs                  Its options, presets, output text and parsers (tested on Windows too)
  PulsePing.Linux.csproj       .NET 8 project; shares Prober, StatsCalculator, NetAdapter and TargetPreset
src/PulsePing.Mac/
  App.cs                       The Mac app (Avalonia): settings, engine events, menu bar icon, windows
  MainWindow.cs                Main window: target/mode/interval, status, stat tiles, graph, log, options
  LatencyGraph.cs              The live latency graph
  MiniWindow.cs                The always-on-top mini view
  PingMonitor.cs               The probe loop on a background thread (same logic as the pulseping command)
  MacSystem.cs                 Router detection, notifications, start at login, keeping the Mac awake
  MacSettings.cs               Settings saved as JSON in ~/Library/Application Support/PulsePing
  Assets/                      App icon and the menu bar icons
  PulsePing.Mac.csproj         .NET 8 + Avalonia project; shares the Windows app's probe, stats, presets and translations
linux/                         install.sh, the systemd user service and README.txt for the Linux download
build-linux.sh                 Builds the Linux packages (needs the .NET 8 SDK)
macos/                         install.sh, the launchd agent and README.txt for the macOS download
build-macos.sh                 Builds and signs the macOS command-line packages (needs a Mac and the .NET 8 SDK)
build-macos-app.sh             Builds PulsePing.app as a signed .dmg and .zip (needs a Mac and the .NET 8 SDK)
build-installer.bat            Builds dist\PulsePing.exe, then the installer if Inno Setup 6 is installed
installer/PulsePing.iss        The per-user installer (Inno Setup script)
installer/sign.ps1             Code signing for releases (Azure Artifact Signing or a PFX), skipped without secrets
winget/                        winget manifest templates and update-manifests.ps1 (see docs/winget.md)
docs/signing.md                How to set up code signing for releases
docs/winget.md                 How to submit a release to winget
tests/Tests.cs                 Automated tests (no test framework needed)
docs/index.html                Project website (static page for GitHub Pages, served from /docs)
docs/screenshot.png            Screenshot used in this README
SECURITY.md                    How to report a security problem, and what the app does
.github/workflows/build.yml    CI: Windows build, tests and installer, Linux and macOS builds and smoke tests;
                               signs (when set up) and publishes releases on v* tags
```

## Roadmap

Ideas for future versions. Contributions are welcome.

**Done**

- [x] Target presets (Global, Sri Lankan operators) and three saved custom URLs
- [x] Quick target switch from the tray menu, with automatic restart while running
- [x] ICMP accepts `host:port` addresses (the port is ignored), e.g. game servers
- [x] Count proxy and gateway errors (HTTP 502, 504, 407) as failed probes
- [x] Repair the "Start with Windows" entry when the `.exe` is moved to another folder
- [x] Ignore expected failures for a short time after the PC wakes from sleep
- [x] Automated tests, run on every build
- [x] Optional TCP-connect probe mode (for game servers that block ping)
- [x] Gaming stability stats (P95, spikes) and router-vs-ISP diagnosis
- [x] Export the log to CSV
- [x] Compact always-on-top mini view
- [x] Command-line mode for scripts
- [x] Light theme (follows Windows, or pick Light / Dark)
- [x] Choose which network adapter or interface to probe from
- [x] One-click toggle for Wi-Fi adapter power saving
- [x] Linux command-line version, with a systemd service for keep-alive
- [x] Translations (Sinhala, Tamil) - pick from the Language menu in the header
- [x] macOS command-line version (Apple Silicon and Intel), with a launchd agent and notifications
- [x] macOS app with live graph, menu bar icon, mini view, notifications and translations
- [x] Per-user Windows installer (no admin rights), next to the portable `.exe`

**Planned**

- [ ] Monitor several targets at once and compare them
- [ ] Auto-detect the current mobile operator and pick its preset
- [ ] More carrier presets for other countries
- [ ] winget package and code-signed releases (the pipeline is ready; needs a signing account and a winget submission)
- [ ] Notarized macOS app (needs an Apple Developer account)

## FAQ

**Can PulsePing get me banned in online games?**
Very unlikely. Anti-cheat systems (Vanguard, BattlEye, Easy Anti-Cheat and others) look for programs that read or change a game's memory, inject code, install drivers or tamper with game traffic. PulsePing does none of these. It never touches the game, runs without admin rights, and only sends its own small requests, like a browser tab in the background. The code is open, so you can check this yourself.

**Are the Valorant region numbers my real in-game ping?**
No, they're estimates. They ping Amazon (AWS) data centres in the cities where Valorant has servers. Riot routes game traffic over its own network, so your in-game ping can be different. They're still useful for comparing regions and spotting a bad connection before you queue.

**Is PulsePing a VPN or a speed booster?**

Neither. It doesn't hide your IP, unblock sites, give free data or raise your download speed above your package, and your traffic goes the same way as before. What it removes is the wake-up delay and the lag spikes after your connection has been idle for a few seconds. It works alongside a VPN, and can show how stable the VPN connection is.

**Does it lower my ping to the game server?**
No. It stops your connection from going idle, which prevents sudden lag spikes. It can't shorten the route to a server.

**Does it work with a VPN?**
Yes, and it doesn't add lag: each probe is under 1 KB. With a VPN on, the latency shown includes the VPN detour, and the Sri Lankan carrier presets lose their point because traffic leaves the country through the VPN first. Use Google or Cloudflare with HTTP HEAD mode instead. Steady traffic can also keep some VPNs from stalling when idle.

**Windows SmartScreen warns me about the .exe. Why?**
Releases aren't code-signed yet (the release pipeline is ready for it, see [docs/signing.md](docs/signing.md)). Click **More info**, then **Run anyway**, or build it yourself from source with `build.bat`.

**What does PulsePing send, and what does it store?**
It sends only the probes you see in the log: an HTTP HEAD request, a ping or a TCP connection to the target you chose, and a ping to your own router. No data, no analytics, no update checks. It stores only its settings (`%APPDATA%\PulsePing\settings.ini`), an error log if something goes wrong, and a CSV file if you export one. Nothing leaves your PC except the probes.

**Why does it sign in to my company's proxy?**
If your network uses a proxy that requires sign-in (common at work), PulsePing answers the proxy's sign-in request with your Windows account, the same way Edge and Chrome do. Windows handles this securely (your password is never sent), and it only happens with the proxy configured in Windows, never with the target websites.

**Something went wrong. Where are the logs?**
Unexpected errors are saved to `%APPDATA%\PulsePing\error.log`. Please attach that file when you [open an issue](../../issues).

## Credits

- Inspired by **[Z Pinger: Network Stabilizer](https://play.google.com/store/apps/details?id=com.zentix.zpinger)** for Android by ZentixTeam, including the idea of carrier presets. PulsePing is an independent project and isn't affiliated with Z Pinger.
- **[Pulitha Mohotti](https://github.com/i12hacku)**: probe and stats fixes, the modern UI, TCP Connect mode, command-line mode, the light theme, the network adapter picker, the v1.3 UI polish, the Wi-Fi power saving switch and the project website.
- **[Kaveesha Nirooshan](https://github.com/knirooshan)**: gaming stats, router-vs-ISP diagnosis, Valorant region check, mini overlay and CSV export.
- **[Umesh Tharuka](https://github.com/umeshtharukaofficial)**: Sinhala and Tamil translations and the Language menu.
- **[Chiran Pathirana](https://github.com/chiranpathirana)**: PulsePing for Mac (the window app and the macOS `pulseping` command), desktop notifications and the loss-cause messages.

Thank you to everyone who reported bugs and suggested ideas!

## Security

PulsePing runs without admin rights (only **Turn off** / **Restore Wi-Fi power saving** asks for them, for the Device Manager setting), never disables HTTPS certificate checks, and lets Windows choose the TLS version. Its release build runs with read-only permissions, uses GitHub Actions pinned to exact versions, and publishes a SHA-256 checksum with each release. To report a security problem, see [SECURITY.md](SECURITY.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Bug reports and feature ideas go in [Issues](../../issues).

## License

[MIT](LICENSE)
