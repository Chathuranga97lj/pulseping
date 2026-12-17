# PulsePing

**A lightweight network keep-alive and latency monitor for Windows.**

PulsePing sends one tiny request to a server every few seconds. This keeps your connection from going idle and shows you how healthy it is in real time: latency, jitter, packet loss and drop-outs.

It was inspired by mobile "network stabilizer" apps, which keep a phone's 4G/5G radio awake, and brings the same idea to the PC.

![PulsePing screenshot](docs/screenshot.png)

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
- **Dual router vs. ISP monitoring**: auto-detects your default router gateway and graphs it alongside your target so you can tell local Wi-Fi/router spikes apart from ISP routing issues.
- **Quick target switch** from the tray menu. Changing the target while running restarts the probes automatically.
- **Adjustable interval**: 0.5 s (Gaming), 1 s (Turbo), 2, 5, 10, 15, 30 or 60 seconds.
- **Live gaming stats** over the last 120 probes: last, average, P95 latency, jitter, spike count, packet loss, and a live **STABLE / SPIKY / UNSTABLE** queue verdict.
- **Live graph**, with a spike threshold line, optional router overlay, and failed probes marked in red.
- **Always-on-top Mini View**: compact draggable overlay with ping, jitter, loss, router ping, and a live sparkline.
- **Activity log**: right-click it to copy, clear, or **export to CSV**.
- **System tray**: keeps running when you close the window. The icon turns green when probes succeed and red when they fail.
- **Alerts** when 3 probes in a row fail, and again when the connection comes back.
- **Start with Windows**: opens minimized to the tray and starts pinging automatically.
- **Keep PC awake** (optional) while pinging.
- **Command line mode** for scripts: run a few probes with no window and get a summary and an exit code. See [Command line](#command-line).
- **Tiny and portable**: a single `.exe` under 100 KB. No installer, no runtime to install, no telemetry.

## Download

Get `PulsePing.exe` from the [Releases](../../releases) page and run it. Windows SmartScreen may warn you because the app isn't code-signed yet. Click **More info**, then **Run anyway**.

## Build from source

You don't need Visual Studio or the .NET SDK. Every Windows 10/11 PC already includes the C# compiler this uses.

```bat
git clone <this repo>
cd pulseping
build.bat
```

The app is written to `dist\PulsePing.exe`. Run `test.bat` to build and run the automated tests.

**Alternative:** open `src/PulsePing/PulsePing.csproj` in Visual Studio or Rider, or run `dotnet build src/PulsePing`.

## Command line

Run one-off probes from a script, with no window and no tray icon. This works while the tray app is running, and it doesn't read or change your settings.

```
PulsePing.exe --probe <target> [--mode http|icmp|tcp] [--count N] [--interval ms] [--timeout ms]
```

| Option | Meaning | Default |
| --- | --- | --- |
| `--probe <target>` | URL, host name or IP address to probe | required |
| `--mode http\|icmp\|tcp` | HTTP HEAD, ICMP ping, or TCP connect to `host:port` (port 443 if none is given) | `http` |
| `--count N` | Number of probes (1-10000) | `4` |
| `--interval ms` | Time between probes (100-3600000) | `1000` |
| `--timeout ms` | Time to wait for each probe (500-30000) | `3000` |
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
4. **Recording:** the result goes into a rolling window of 120 samples. Stats come from that window:
   - **Jitter** is the average change in latency between consecutive successful probes.
   - **Loss** is the share of failed probes.

Steady traffic helps in a few ways:

- **Wi-Fi power saving:** stops the adapter from dozing between packets, which causes latency spikes.
- **USB 4G/5G modems and phone hotspots:** stops the radio from dropping into its idle state.
- **Routers and firewalls:** keeps NAT entries from timing out.

**Tip:** for the best results on Wi-Fi, also turn off the adapter's power saving:

- **Device Manager:** go to *Network adapters*, open your Wi-Fi adapter's *Properties*, then *Power Management*, and untick *Allow the computer to turn off this device to save power*.
- **Power Options:** open *Change advanced power settings*, go to *Wireless Adapter Settings*, and set *Power Saving Mode* to *Maximum Performance*.

## Project structure

```
build.bat                      One-click build (uses the compiler built into Windows)
test.bat                       Builds and runs the automated tests
src/PulsePing/
  Program.cs                   Entry point, single-instance guard, --minimized switch
  CommandLine.cs               Command line mode (--probe) for scripts
  MainForm.cs                  Main window, tray icon, scheduling, statistics, sleep/wake
  Prober.cs                    HTTP HEAD / ICMP / TCP connect probe and timing
  AppSettings.cs               Settings in %APPDATA%\PulsePing\settings.ini
  StartupHelper.cs             "Start with Windows" (HKCU Run key), repaired if the .exe moves
  ErrorReporter.cs             Writes unexpected errors to %APPDATA%\PulsePing\error.log
  TargetPreset.cs              Built-in target presets (edit here to add more)
  Theme.cs                     Colors, fonts, drawing helpers, dark title bar
  LogEntry.cs                  Log line model
  Controls/                    Custom dark controls: StatTile, LatencyGraph, Card, StatusPill,
                               FlatButton, DarkComboBox, DarkCheckBox
  Properties/AssemblyInfo.cs   Version number
  Resources/app.ico            App icon
  app.manifest                 DPI awareness, no admin rights needed
  PulsePing.csproj             For Visual Studio / dotnet build
tests/Tests.cs                 Automated tests (no test framework needed)
.github/workflows/build.yml    CI build and tests; publishes a release on v* tags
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

**Planned**

- [ ] Monitor several targets at once and compare them
- [ ] Auto-detect the current mobile operator and pick its preset
- [ ] More carrier presets for other countries
- [ ] One-click toggle for Wi-Fi adapter power saving
- [ ] Choose which network adapter or interface to probe from
- [ ] Light theme
- [ ] Translations (Sinhala, Tamil, ...)
- [ ] Installer / winget package and code-signed releases

## FAQ

**Can PulsePing get me banned in online games?**
Very unlikely. Anti-cheat systems (Vanguard, BattlEye, Easy Anti-Cheat and others) look for programs that read or change a game's memory, inject code, install drivers or tamper with game traffic. PulsePing does none of these. It never touches the game, needs no admin rights, and only sends its own small requests, like a browser tab in the background. The code is open, so you can check this yourself.

**Does it lower my ping to the game server?**
No. It stops your connection from going idle, which prevents sudden lag spikes. It can't shorten the route to a server.

**Does it work with a VPN?**
Yes, and it doesn't add lag: each probe is under 1 KB. With a VPN on, the latency shown includes the VPN detour, and the Sri Lankan carrier presets lose their point because traffic leaves the country through the VPN first. Use Google or Cloudflare with HTTP HEAD mode instead. Steady traffic can also keep some VPNs from stalling when idle.

**Windows SmartScreen warns me about the .exe. Why?**
The app isn't code-signed yet. Click **More info**, then **Run anyway**, or build it yourself from source with `build.bat`.

**Something went wrong. Where are the logs?**
Unexpected errors are saved to `%APPDATA%\PulsePing\error.log`. Please attach that file when you [open an issue](../../issues).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Bug reports and feature ideas go in [Issues](../../issues).

## License

[MIT](LICENSE)
