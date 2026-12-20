PulsePing for macOS
===================

Keeps your connection awake with one tiny probe every few seconds, and shows latency,
jitter, packet loss and whether trouble is your router or your ISP.

Install (no sudo needed; goes to ~/.local/bin):

    ./install.sh              install or update
    ./install.sh --service    also run it in the background at every login (launchd)
    ./install.sh --uninstall  remove it

Or just run ./pulseping from this folder.

Examples:

    pulseping                        Google, HTTP HEAD every 5 s, until Ctrl+C
    pulseping 1.1.1.1 -m icmp        ping Cloudflare (least data), router alongside
    pulseping hutch -m tcp -i 1      Hutch's network, every second
    pulseping -q --csv ~/ping.csv    quiet keep-alive with a CSV log
    pulseping 1.1.1.1 -m icmp --notify   pop-up alert when it drops / comes back
    pulseping --list                 all the presets
    pulseping --help                 every option

Notes for macOS:

  - The router (default gateway) is found automatically; if .NET can't see it,
    pulseping asks "route -n get default".
  - When the connection drops, pulseping says whether the Mac lost its network
    (Wi-Fi/cable), the router stopped answering, or the ISP is the problem.
  - The Windows app's Wi-Fi power saving switch doesn't exist on macOS.
  - Keep the Mac awake while logging: caffeinate -i pulseping ...
  - Wi-Fi latency spikes of 20-100 ms to the router can come from the Mac itself
    (AirDrop/Handoff briefly switch the Wi-Fi channel).
  - If macOS says the program "can't be opened", run:
        xattr -d com.apple.quarantine ./pulseping

Website: https://chathuranga97lj.github.io/pulseping/
Source:  https://github.com/Chathuranga97lj/pulseping
