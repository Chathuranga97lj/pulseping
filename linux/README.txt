PulsePing for Linux
===================

Keeps your connection awake with one tiny probe every few seconds, and shows latency,
jitter, packet loss and whether trouble is your router or your ISP.

Install (no sudo needed; goes to ~/.local/bin):

    ./install.sh              install or update
    ./install.sh --service    also run it in the background at every login
    ./install.sh --uninstall  remove it

Or just run ./pulseping from this folder.

Examples:

    pulseping                        Google, HTTP HEAD every 5 s, until Ctrl+C
    pulseping 1.1.1.1 -m icmp        ping Cloudflare (least data)
    pulseping hutch -m tcp -i 1      Hutch's network, every second
    pulseping -q --csv ~/ping.csv    quiet keep-alive with a CSV log
    pulseping --list                 all the presets
    pulseping --help                 every option

Wi-Fi power saving also causes lag spikes on Linux. To turn it off until the next reboot:

    iw dev                                   # find your Wi-Fi interface, e.g. wlan0
    sudo iw dev wlan0 set power_save off

To keep it off with NetworkManager, create /etc/NetworkManager/conf.d/wifi-powersave-off.conf:

    [connection]
    wifi.powersave = 2

then run: sudo systemctl restart NetworkManager

Website: https://chathuranga97lj.github.io/pulseping/
Source:  https://github.com/Chathuranga97lj/pulseping
