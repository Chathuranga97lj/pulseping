#!/bin/sh
# Installs pulseping for the current user on macOS (no sudo): the program goes to ~/.local/bin.
#
#   ./install.sh               install or update pulseping
#   ./install.sh --service     also run it in the background at every login (launchd agent)
#   ./install.sh --uninstall   remove the program and the agent
#   CSV=/path/file.csv ./install.sh --service   choose where the agent's CSV log goes
set -eu

here="$(cd "$(dirname "$0")" && pwd)"
bin="$HOME/.local/bin"
label="com.pulseping.agent"
agent="$HOME/Library/LaunchAgents/$label.plist"
csv="${CSV:-$HOME/Library/Logs/pulseping/pulseping.csv}"
domain="gui/$(id -u)"
service=0
uninstall=0

for arg in "$@"; do
  case "$arg" in
    --service) service=1 ;;
    --uninstall) uninstall=1 ;;
    -h|--help) sed -n '2,7p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "install.sh: unknown option $arg (try --help)" >&2; exit 2 ;;
  esac
done

stop_agent() { launchctl bootout "$domain/$label" 2>/dev/null || true; }

if [ "$uninstall" = 1 ]; then
  if [ -f "$agent" ]; then
    stop_agent
    rm -f "$agent"
    echo "Removed the pulseping agent."
  fi
  rm -f "$bin/pulseping"
  echo "Removed $bin/pulseping."
  exit 0
fi

if [ ! -f "$here/pulseping" ]; then
  echo "install.sh: can't find the pulseping program next to this script." >&2
  exit 1
fi

mkdir -p "$bin"
install -m 755 "$here/pulseping" "$bin/pulseping"
# A downloaded tarball is quarantined by Gatekeeper; this copy was built and signed locally.
xattr -d com.apple.quarantine "$bin/pulseping" 2>/dev/null || true
echo "Installed $bin/pulseping ($("$bin/pulseping" --version))."

case ":$PATH:" in
  *":$bin:"*) ;;
  *) echo "Note: $bin isn't on your PATH yet. Add this line to ~/.zprofile, then open a new Terminal:"
     echo "  export PATH=\"\$HOME/.local/bin:\$PATH\"" ;;
esac

if [ "$service" = 1 ]; then
  case "$csv" in
    /Volumes/*) echo "Note: $csv is on an external drive. If the drive isn't plugged in at login," \
                     "the agent can't write its log until it is." ;;
  esac
  mkdir -p "$HOME/Library/LaunchAgents" "$HOME/Library/Logs" "$(dirname "$csv")"
  stop_agent
  sed -e "s#__HOME__#$HOME#g" -e "s#__CSV__#$csv#g" "$here/$label.plist" > "$agent"
  chmod 644 "$agent"
  launchctl bootstrap "$domain" "$agent"
  echo "The pulseping agent is running and will start at every login."
  echo "  CSV log: $csv"
  echo "  Status:  launchctl print $domain/$label | head -20"
  echo "  Log:     tail -f ~/Library/Logs/pulseping.log"
  echo "  Stop:    ./install.sh --uninstall   (or: launchctl bootout $domain/$label)"
fi
