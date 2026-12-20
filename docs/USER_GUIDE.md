# PulsePing v1.5.0 user guide

Updated: 20 December 2026 · [සිංහල අනුවාදය (Sinhala version)](USER_GUIDE.si.md)

## What PulsePing is

PulsePing is a free, open-source app that keeps your internet connection awake and shows how healthy it is, live. On Windows it is a single portable `.exe` of under 200 KB; on a Mac it is a window app with a menu bar icon; on Linux (and the Mac) it is also the `pulseping` terminal command. No ads, no telemetry.

**The problem.** When a connection sits idle for a few seconds, Wi-Fi adapters and 4G/5G modems (including phone hotspots and USB dongles) drop into power-saving mode. The next packet waits for the radio to wake up, and you feel that as a lag spike in a game or a freeze in a call.

**What PulsePing does.** Every few seconds it sends one tiny probe (under 1 KB) to a server you choose, so the link never goes idle. It also pings your own router at the same time, and turns the results into latency, jitter, packet loss and a plain verdict: Stable, Spiky or Unstable.

It does not touch your games or other apps, and it runs without admin rights. The only setting it ever changes is Wi-Fi power saving, and only when you click that switch. Source code and releases: [github.com/Chathuranga97lj/pulseping](https://github.com/Chathuranga97lj/pulseping).

## What's new in v1.5.0

Version 1.5.0 brings PulsePing to the Mac, both as a window app and as the `pulseping` command.

| Area | What changed |
| --- | --- |
| Mac app | A window app for macOS 12 or later (Apple Silicon and Intel) with the live graph, stats, verdict and diagnosis, a menu bar icon that changes colour, a mini view and drop notifications. See [PulsePing on Mac](#pulseping-on-mac). |
| Mac command | The `pulseping` terminal command now runs on macOS too, with an optional background agent. |
| Drop alerts | When the connection is lost, PulsePing says why: the computer lost its network, the router stopped answering, or the router answers and the ISP is the problem. |
| Notifications | `--notify` shows a desktop notification on drops and recoveries (Mac and Linux). The Mac app has it built in. |

**Heads-up for Mac users:** the app isn't notarized yet, so macOS blocks it the first time. [First launch on a Mac](#first-launch-on-a-mac) shows how to allow it.

Version 1.4.0 added the Linux version, the one-click Wi-Fi power saving switch on Windows, and Sinhala and Tamil. Version 1.3.0 added the light theme, the adapter picker and SHA-256 checksums on every release.

## Install and first run

On Windows, PulsePing needs Windows 10 or 11 and nothing else: there is nothing to install. On a Mac, see [PulsePing on Mac](#pulseping-on-mac); on Linux, see [PulsePing on Linux](#pulseping-on-linux).

1. Open the [Releases page](https://github.com/Chathuranga97lj/pulseping/releases) and download `PulsePing.exe` from the latest release.
2. Optional but recommended: check the download is genuine. In the folder where you saved it, open a command prompt and run `certutil -hashfile PulsePing.exe SHA256`. The result must match the SHA-256 shown on the release page.
3. Double-click `PulsePing.exe`. If Windows SmartScreen warns you, click **More info**, then **Run anyway**. The warning appears because the app isn't code-signed yet, not because something is wrong.
4. Put the `.exe` anywhere you like, for example `Documents\PulsePing`. If you move it later, “Start with Windows” repairs itself.

Settings are saved automatically in `%APPDATA%\PulsePing\settings.ini`. To start fresh, close PulsePing and delete that file.

## Quick start

Five steps get you from a fresh download to a monitored, stable connection in under a minute.

1. **Pick a target** from the Target list. Google, Google DNS (8.8.8.8) or Cloudflare (1.1.1.1) work for almost everyone.
2. **Pick a mode.** HTTP HEAD (the default) works everywhere. ICMP Ping uses the least data; if ICMP shows only failures (some networks block it), use TCP Connect.
3. **Set the interval.** 5 seconds keeps most connections awake; use 1 second while gaming.
4. **Click Start.** The status pill shows Measuring… for the first few probes, then Stable, Spiky or Unstable.
5. **Minimise it.** With **Minimize to tray on close** on, closing the window keeps PulsePing running in the tray. Turn on **Start with Windows** if you want it every time you log in.

## Feature guide

The main window has a header bar, a settings card, live stats, a graph and an activity log. Each part is explained below, top to bottom.

### Targets

The Target list chooses where probes go. Pick one near you and reliable; the target does not change your game or browsing traffic.

| Group | Targets | Good for |
| --- | --- | --- |
| Global | Google (default), Cloudflare 1.1.1.1, Google DNS 8.8.8.8, YouTube, Fast.com | Everyday keep-alive, any country |
| Valorant (est.) | AWS Mumbai, Singapore, Bahrain, Hong Kong, Tokyo, Frankfurt | Rough idea of game-region latency |
| Sri Lanka | Hutch, Dialog, SLT-Mobitel, Airtel | Keeping probes inside your SIM's or router's operator network |
| Custom URL 1–3 | Any address you type: `example.com`, `https://site.com`, an IP, or `host:port` | Your own server, a game server IP |

To use a custom target, choose **Custom URL 1**, type the address in the box next to it, and press **Enter**. Your three custom addresses are saved automatically.

### Probe modes

| Mode | What it sends | Data per hour at 5 s | Use it when |
| --- | --- | --- | --- |
| ICMP Ping | A classic ping packet | about 0.1 MB | Lowest data and true ping times; best for game servers |
| TCP Connect | Opens and closes a connection (port 443 by default) | about 0.25 MB | ICMP is blocked, e.g. some hotspots or office networks |
| HTTP HEAD (default) | A tiny web request, headers only | about 0.7–1.4 MB | Works on every network, including behind a VPN or proxy |

HTTP mode treats proxy errors (407, 502, 504) as failures, so it catches captive portals and broken proxies that a ping would miss.

### Interval

Interval is the time between probes, from 0.5 to 60 seconds. Shorter catches more spikes but uses more data. Most power-saving kicks in after about 10 seconds of silence, so anything at 5 seconds or less keeps the link awake.

### Status pill and diagnosis

The pill in the header shows the overall rating. Hover it to see why.

- **Stable**: low jitter, no loss, few spikes.
- **Spiky**: mostly fine, but some probes go above the spike threshold (80 ms by default).
- **Unstable**: packet loss or frequent large spikes.

The diagnosis line under the stats compares your router with the internet target. If the router is also slow, the problem is your Wi-Fi or local network; if only the target is slow, it is your ISP or the route beyond.

### Live stats

All stats cover the last 120 probes. Hover any tile for an explanation.

| Stat | Meaning |
| --- | --- |
| Last | Latency of the most recent probe |
| Average | Mean latency of the last 120 probes |
| P95 | 95% of probes were faster than this; a better “worst normal” figure than the maximum |
| Jitter | How much latency varies probe to probe; under 10 ms is smooth for games and calls |
| Spikes | Probes above the threshold, shown as “3 of 18” |
| Loss | Percentage of probes that failed |

### Graph

The graph shows the last 120 probes. The time axis runs from how far back that is (for example “10 min ago” at a 5 s interval) to “now”. The main line is the target; a second line is your router. A dashed line marks the spike threshold, and failed probes are marked in red.

### Router probe

With the **Router probe** box ticked (on by default), PulsePing also pings your default gateway on every probe. This powers the diagnosis line and the router line on the graph. The router is found again automatically when you change networks.

### Adapter picker

Click **Adapter** in the header to choose which network connection probes use: Wi-Fi, Ethernet, a USB 4G dongle, a phone hotspot or a VPN adapter. **Automatic** uses Windows' normal route. This is useful when the PC has two connections and you want to keep a specific one awake.

### Wi-Fi power saving switch

Wi-Fi power saving is a common cause of lag spikes, so PulsePing can turn it off for you. Open the **Adapter** menu: its last part shows whether power saving is on, for example *Wi-Fi power saving: on (adapter)*.

- **Turn off Wi-Fi power saving** sets the power plan's Wireless Adapter setting to Maximum Performance (plugged in and on battery), and unticks Device Manager's *Allow the computer to turn off this device to save power* for your Wi-Fi adapter. The Device Manager part needs admin rights, so Windows asks once. Saying No leaves that part as it was.
- **Restore Wi-Fi power saving** puts back exactly what was there before. It doesn't touch anything you had already turned off yourself.

These items only appear on PCs with Wi-Fi. On a laptop, turning power saving off uses a little more battery.

### Theme

Click **Theme** to choose **System**, **Light** or **Dark**. System follows Windows and switches live when you change it in Windows settings.

### Language

Click **Language** in the header and pick **English**, **සිංහල** (Sinhala) or **தமிழ்** (Tamil), then restart PulsePing. Labels that aren't translated yet stay in English. The activity log and CSV exports always stay in English, so they're easy to share.

### Mini View

Click **Mini** for a small, always-on-top overlay showing ping, target, jitter, loss and router ping, with a live mini graph. Drag it anywhere; it snaps to screen edges and never steals focus from your game (it shows over games in borderless or windowed mode). Double-click it to open the main window, right-click it to start or stop, and close it with its × or the **Mini** button.

### Regions

Click **Regions** to test several Valorant-area AWS regions at once. Results are ranked, and the fastest gets a **Best** tag. These are estimates from AWS endpoints near Riot's servers, not Riot's own servers, so treat them as a guide.

### Activity log

Every probe is logged with a time, target, result and latency. Failed probes have a red-tinted row. Use **Copy** to copy the log, **Export CSV** to save it for a spreadsheet, and **Clear** to empty it.

### Tray, alerts and options

- **Tray icon**: green when probes succeed, red when they fail. Left-click opens the window; right-click for Open, Start/Stop, a quick **Target** switch and Exit.
- **Alerts**: a tray notification when 3 probes in a row fail, and again when the connection comes back.
- **Start with Windows**: launches PulsePing minimised to the tray when you log in.
- **Keep PC awake while running**: stops Windows from sleeping while PulsePing is pinging.
- **Start pinging when the app opens** and **Minimize to tray on close**: tick these for a set-and-forget setup.
- After sleep or wake, PulsePing waits 30 seconds before judging the connection, so wake-up failures do not count against it.

### Command line

For scripts and quick checks, run PulsePing from a command prompt without opening the window:

```
PulsePing.exe --probe 8.8.8.8 --mode icmp --count 10 --interval 1000
PulsePing.exe --probe example.com:443 --mode tcp --count 5
PulsePing.exe --probe https://www.google.com --mode http --timeout 3000
```

Options: `--mode http|icmp|tcp` (default http), `--count` (default 4), `--interval` (ms, default 1000), `--timeout` (ms, default 3000), `--adapter`. Exit code 0 means all probes succeeded, 1 means some failed, 2 means invalid arguments.

## PulsePing on Mac

On a Mac (macOS 12 or later, Apple Silicon or Intel) you can use the PulsePing app, the `pulseping` terminal command, or both. Neither needs .NET.

**Install the app**

1. From the [Releases page](https://github.com/Chathuranga97lj/pulseping/releases), download `PulsePing-1.5.0-macOS-arm64.dmg` for Apple Silicon (M1 and later), or `PulsePing-1.5.0-macOS-x64.dmg` for an Intel Mac. Not sure which you have? Apple menu → About This Mac: "Chip: Apple M…" means Apple Silicon.
2. Open the `.dmg` and drag **PulsePing** to **Applications**.

### First launch on a Mac

The app is signed but not notarized yet (notarizing needs a paid Apple Developer account), so macOS blocks it the first time:

- **macOS 15 (Sequoia) or later:** open PulsePing once and close the warning. Go to **System Settings → Privacy & Security**, scroll down and click **Open Anyway**, then confirm.
- **macOS 12 to 14:** right-click PulsePing in Applications, choose **Open**, then **Open** again.

After that it opens normally. If you prefer Terminal: `xattr -dr com.apple.quarantine /Applications/PulsePing.app`.

**Use the app**

The window has the same Target, Mode and Interval choices as the Windows app, plus Start/Stop, the stat tiles, the diagnosis line, the live graph with the router alongside, and the activity log with Copy, Clear and **Export CSV**.

- **Menu bar icon:** turns green, orange or red with the connection. Its menu shows the current ping and verdict, and has Open PulsePing, Start/Stop, Mini view and Exit. Closing the window keeps PulsePing running there; turn off **Close to menu bar** to quit instead.
- **Notifications:** with **Notify on drops** on, macOS tells you when the connection drops and when it comes back, and whether Wi-Fi, the router or the ISP is to blame.
- **Mini view:** a small window that stays on top, with the current latency and verdict.
- **Options:** Keep Mac awake while running, Start pinging when the app opens, Start at login (opens in the menu bar), English / සිංහල / தமிழ், and System / Light / Dark.

Settings are saved in `~/Library/Application Support/PulsePing/settings.json`. The default interval is 5 s; you can pick 0.5 to 10 s.

**The `pulseping` command on a Mac**

Download `pulseping-osx-arm64.tar.gz` (Apple Silicon) or `pulseping-osx-x64.tar.gz` (Intel), then:

```
tar xzf pulseping-osx-arm64.tar.gz
cd pulseping-osx-arm64
./install.sh              # or ./install.sh --service to keep it running in the background
```

It works like the Linux version below. `--notify` shows Mac notifications, and `./install.sh --service` adds a background agent that starts at login and logs drops, recoveries and summaries to `~/Library/Logs/pulseping.log`. To keep the Mac awake while logging, run it as `caffeinate -i pulseping …`.

## PulsePing on Linux

On Linux, PulsePing is the `pulseping` terminal command, with the same probes, rolling stats, verdict and router-vs-ISP diagnosis as the Windows app. It's one self-contained file, so you don't need .NET or Mono.

**Install**

1. From the [Releases page](https://github.com/Chathuranga97lj/pulseping/releases), download `pulseping-linux-x64.tar.gz` for most PCs, or `pulseping-linux-arm64.tar.gz` for a Raspberry Pi or other ARM board.
2. Optional: check it with `sha256sum -c pulseping-linux-x64.tar.gz.sha256`.
3. Unpack and install it. No sudo is needed: it goes to `~/.local/bin`.

```
tar xzf pulseping-linux-x64.tar.gz
cd pulseping-linux-x64
./install.sh              # or ./install.sh --service to keep it running in the background
```

**Use**

```
pulseping                        Google, HTTP HEAD every 5 s, until Ctrl+C
pulseping 1.1.1.1 -m icmp        ping Cloudflare (least data)
pulseping hutch -m tcp -i 1      Hutch's network, every second
pulseping -q --csv ~/ping.csv    quiet keep-alive with a CSV log
pulseping --list                 all the presets
```

Each probe prints one line with the router's ping beside it. Every 12 probes it prints the rolling stats with the Stable, Spiky or Unstable verdict and the diagnosis, and Ctrl+C prints a summary. When the connection drops, it says whether the network, the router or the ISP is the problem; add `--notify` for a desktop notification too. Like `ping`, `-i` and `-W` take seconds. The Windows `--probe` mode takes milliseconds.

**In the background:** `./install.sh --service` starts PulsePing at every login, pinging Cloudflare every 5 s in quiet mode. Quiet mode logs only drops, recoveries and a summary every 15 minutes: read them with `journalctl --user -u pulseping -f`. To change the target or interval, run `systemctl --user edit pulseping`.

**Wi-Fi power saving on Linux:** `sudo iw dev wlan0 set power_save off` turns it off until the next reboot. With NetworkManager, put `[connection]` and `wifi.powersave = 2` in `/etc/NetworkManager/conf.d/wifi-powersave-off.conf` and restart NetworkManager to keep it off.

**Remove it:** `./install.sh --uninstall`.

## Recommended settings

For most people, ICMP Ping to Google DNS or Cloudflare every 5 seconds with Router probe on is the right setup. Adjust for your situation:

| Situation | Target | Mode | Interval | Notes |
| --- | --- | --- | --- | --- |
| Phone hotspot (Hutch, Dialog, Mobitel, Airtel) | Google 8.8.8.8 or Cloudflare 1.1.1.1 | ICMP; TCP if ICMP fails | 5 s | Keep Router probe on to see whether the phone link or the carrier is the problem. If the PC joins the hotspot over Wi-Fi, turn off Wi-Fi power saving |
| USB 4G/5G dongle or home router | Google or Cloudflare | ICMP | 5 s | Pick the dongle in **Adapter** if the PC also has Wi-Fi |
| Online gaming | Nearest region from **Regions**, or the game server IP as a Custom URL | ICMP or TCP | 1 s | Use Mini View on top of the game |
| Video calls / work from home | Google or Cloudflare | ICMP | 2–5 s | Watch Jitter: under 10 ms is smooth |
| Using a VPN | Google or Cloudflare | HTTP HEAD | 5 s | Pick the VPN adapter in **Adapter** to test through the tunnel |
| Lowest data use | Cloudflare 1.1.1.1 | ICMP | 10 s | About 0.05 MB per hour |
| Checking your carrier | Your carrier from the Sri Lanka group | HTTP or TCP | 5 s | Carrier websites can be slow to respond; compare with Google before blaming the network |
| Mac | Google or Cloudflare | ICMP | 5 s | Turn on Notify on drops and Start at login; the menu bar icon shows the state at a glance |
| Linux PC or Raspberry Pi | `cloudflare` | `-m icmp` | `-i 5` | `./install.sh --service` keeps it running at every login |

## Questions and answers

These are the questions people have asked about PulsePing since launch, with straight answers.

### Will it get me banned in online games? Is it safe with anti-cheat?

Yes, it is safe. PulsePing never opens, reads or injects into any game, and it does not change Windows network settings. It only sends its own small probes, like running `ping` in a command prompt. Anti-cheat systems (Vanguard, Easy Anti-Cheat, BattlEye) have no reason to flag it.

### Is PulsePing a VPN or a speed booster?

Neither. It doesn't hide your IP, unblock sites, give free data or raise your download speed above your package, and your traffic goes the same way as before. What it removes is the wake-up delay and the lag spikes after your connection has been idle for a few seconds. A plain `ping -t 1.1.1.1` keeps a link awake too. PulsePing adds the tray icon, start at login, stats, graph, alerts and the router-vs-ISP check.

### Will it lower my game ping?

No app can make the path to a game server shorter. What PulsePing does is stop the extra lag caused by your Wi-Fi or mobile radio falling asleep between packets. If your ping is high all the time, the cause is distance or your ISP's route; if it jumps randomly, PulsePing often helps and will show you where the jumps come from.

### Does it work with a VPN? Will it make the VPN laggy?

It works, and it adds no noticeable load: one probe of under 1 KB every few seconds. With a VPN on, probes go through the tunnel, so you see the VPN's real latency. To keep the VPN link itself awake, choose the VPN adapter in **Adapter** and use HTTP HEAD or TCP mode, since some VPNs drop ICMP.

### How much data does it use?

Very little. At the default 5-second interval:

| Mode | Per hour | Per 24 hours |
| --- | --- | --- |
| ICMP Ping | about 0.1 MB | about 2 MB |
| TCP Connect | about 0.25 MB | about 6 MB |
| HTTP HEAD | about 0.7–1.4 MB | about 17–34 MB |

A 1-second interval uses about five times as much. Router monitoring stays on your local network and uses no mobile data.

### Will it use my data package? What about night or YouTube packages?

PulsePing's probes count as normal internet traffic, so they come out of your main (anytime) data, not a YouTube, social-media or night-only package. Choosing the YouTube target does not make it count as YouTube data. If your main data runs out, stop PulsePing, because the carrier may charge out-of-bundle rates or block the traffic.

### What is the Custom URL for? How do I find a game server's address?

Custom URL lets you probe any server: your own website, a work server, or the game server you play on. To find a game server's IP, look in the game's network stats overlay, or open **Resource Monitor** → Network → TCP Connections while playing and note the remote address the game uses. Many games use UDP, which PulsePing cannot probe directly; in that case ping the same IP with ICMP, or use the nearest region from **Regions**.

### Which mode is best for a phone hotspot?

ICMP Ping to 8.8.8.8 or 1.1.1.1 every 5 seconds, with Router probe on. If ICMP shows only failures, switch to TCP Connect. HTTP mode works too but uses more data, and carrier websites (such as Hutch's) can respond slowly, which looks like lag even when your connection is fine.

### Are the Valorant numbers accurate?

They are estimates. PulsePing probes Amazon (AWS) servers in the same regions as Riot's game servers, because Riot's own servers don't answer pings. Expect the real in-game ping to be close but not identical. That is why those targets are labelled “(est.)”.

### Does it work on a Mac, Linux, a phone or a smart TV?

Mac and Linux, yes: see [PulsePing on Mac](#pulseping-on-mac) and [PulsePing on Linux](#pulseping-on-linux). There's no phone or smart TV version. For Android, the original inspiration, Z Pinger: Network Stabilizer, is on the Play Store. Smart TVs (for example Samsung live-TV apps) can't run it, and running PulsePing on a PC on the same Wi-Fi does not keep the TV's own connection awake.

### Why does it ask for admin rights?

Only **Turn off** and **Restore Wi-Fi power saving** ask, because Windows protects the Device Manager setting they change. Windows shows one UAC prompt each time you click one of them. Probing, stats and everything else run as you, without admin rights. The Mac and Linux versions never ask for admin rights.

### What does it send, and what does it store?

It sends only the probes to the target you chose and to your router. There is no account, no analytics and no phoning home. It stores your settings in `%APPDATA%\PulsePing\settings.ini` and errors in `%APPDATA%\PulsePing\error.log`. Nothing else leaves your PC.

### Is it safe? Has it been checked?

The full source code is public on GitHub, every release is built automatically by GitHub Actions from that code, and each release lists a SHA-256 checksum you can verify. A full code and security review before v1.3.0 found no harmful behaviour: no hidden network calls and no file access outside its own settings folder. The Wi-Fi power saving switch added in v1.4.0 was reviewed the same way: its admin part can only change the power setting of the Wi-Fi adapters that are actually installed.

### Why does Windows show a SmartScreen warning?

The app isn't code-signed yet, because signing certificates are expensive for a free project. Windows warns about any new unsigned app. Verify the checksum, then click **More info** → **Run anyway**.

### My office or campus Wi-Fi needs a sign-in. Will it work?

If a captive portal or proxy needs sign-in, HTTP mode will show failures (407, 502 or 504) until you sign in through your browser. That is useful: it tells you the connection isn't really online yet.

### What happened to the project? Is it still maintained?

Yes. PulsePing went from a first release to v1.5.0 in a few weeks, with contributions from the community: TCP mode, command line, light theme, adapter picker, UI polish, the Wi-Fi power saving switch, the website and the Sinhala and Tamil translations all came from contributors. v1.4.0 added the Linux version, and v1.5.0 the Mac app and Mac command, both built by a contributor. Updates appear on the Releases page.

## Tips for a more stable connection

PulsePing tells you where the problem is; these changes often fix it.

- **Read the router line first.** If your router itself shows spikes, the problem is inside your home: weak Wi-Fi, a busy channel, or a phone hotspot far from the PC. Fix that before blaming your ISP.
- **Move closer or use a cable.** For a phone hotspot, keep the phone near the PC and on charge; phones throttle hotspots when the battery is low or hot. A USB-tethered hotspot is usually steadier than Wi-Fi.
- **Use 5 GHz Wi-Fi** if your router offers it. It has less interference than 2.4 GHz, at shorter range.
- **Turn off Wi-Fi power saving.** Open **Adapter** → **Turn off Wi-Fi power saving** and accept the Windows prompt. Also set the Windows power plan to Best performance while gaming.
- **Pause big downloads.** Steam updates, cloud backups and Windows Update can cause spikes on slow links. If spikes start suddenly, check what else is downloading.
- **Compare targets before blaming a carrier.** If Google is smooth but a carrier's website is slow, the website is slow, not your connection.
- **Export a CSV when you complain.** A log showing loss and spikes with times is strong evidence when you contact your ISP.
- **Keep the interval sensible.** 5 seconds is enough to stop power saving. 0.5–1 second is only worth it while actively gaming or diagnosing.

## Troubleshooting

| Problem | Likely cause | Fix |
| --- | --- | --- |
| Every ICMP probe fails | The network or firewall blocks ping | Switch to TCP Connect or HTTP HEAD |
| Every probe fails in all modes | No internet, wrong adapter, or a sign-in page | Set **Adapter** to Automatic, open a browser and sign in to any portal |
| HTTP shows 407, 502 or 504 | A proxy or captive portal | Sign in through your browser, or use ICMP |
| Latency is high only on a carrier target | That website responds slowly | Compare with Google or Cloudflare |
| Router line is missing | Router probe is off, or no gateway found (some VPNs) | Tick Router probe; the router is found again on network change |
| App opened in light mode | Windows is in light mode and Theme is System | **Theme** → **Dark** |
| Start with Windows stopped working | The `.exe` was moved | Open PulsePing once from its new place; it repairs the entry |
| A selected adapter vanished | It was unplugged or disabled | PulsePing falls back to Automatic; pick it again when it's back |
| Probes fail for a moment after waking the PC | The network is reconnecting | Normal: failures in the first 30 s after wake are ignored |
| The menu still says *Wi-Fi power saving: on (adapter)* | You said No to the Windows prompt | Click it again and choose Yes; the power plan part is already done |
| The window is still in English after picking a language | The language applies after a restart | Close PulsePing from the tray (Exit) and open it again |
| Linux: `pulseping: command not found` | `~/.local/bin` isn't on your PATH yet | Log out and back in, or add `export PATH="$HOME/.local/bin:$PATH"` to `~/.profile` |
| Linux: every ICMP probe fails | ICMP is blocked, or ping isn't allowed for your user | Use `-m tcp` or `-m http` |
| Mac: "PulsePing can't be opened" or "Apple could not verify…" | The app isn't notarized yet | See [First launch on a Mac](#first-launch-on-a-mac) |
| Mac: no notifications appear | macOS hasn't allowed them | System Settings → Notifications → **Script Editor** (PulsePing's alerts appear under it) → allow notifications |
| Mac: the router line is missing | The router doesn't answer ping, or no default route | Normal on some networks; the target stats still work |
| The app crashed or behaved oddly | A bug | Send `%APPDATA%\PulsePing\error.log` with a GitHub issue |

## Help, contributing and credits

PulsePing is MIT-licensed and community-built; bug reports, ideas and pull requests are welcome.

- **Report a bug or request a feature:** open an issue on [GitHub](https://github.com/Chathuranga97lj/pulseping/issues). Attach `error.log` and say which mode and target you used.
- **Report a security issue:** follow `SECURITY.md` in the repository instead of opening a public issue.
- **Contribute code:** read `CONTRIBUTING.md`. The app builds with Windows' own C# compiler using `build.bat`, and `test.bat` runs the test suite.
- **Website:** [chathuranga97lj.github.io/pulseping](https://chathuranga97lj.github.io/pulseping/)
- **Download:** [Releases](https://github.com/Chathuranga97lj/pulseping/releases). Full change history: `CHANGELOG.md`.

**Credits**

- Inspired by [Z Pinger: Network Stabilizer](https://play.google.com/store/apps/details?id=com.zentix.zpinger) by ZentixTeam, the Android app whose idea started this project.
- Pulitha Mohotti ([i12hacku](https://github.com/i12hacku)): TCP mode, command line, light theme, adapter picker, UI polish, the Wi-Fi power saving switch, the website and bug fixes.
- Umesh Tharuka ([umeshtharukaofficial](https://github.com/umeshtharukaofficial)): the Sinhala and Tamil translations and the Language menu.
- Chiran Pathirana ([chiranpathirana](https://github.com/chiranpathirana)): PulsePing for Mac (the app and the macOS command), notifications and the loss-cause messages.
- Kaveesha Nirooshan ([knirooshan](https://github.com/knirooshan)): router diagnosis improvements, network-change handling and the Valorant region estimates.
- Created and maintained by Chathuranga ([Chathuranga97lj](https://github.com/Chathuranga97lj)).
