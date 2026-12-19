#!/bin/sh
# Installs pulseping for the current user (no sudo): the program goes to ~/.local/bin.
#
#   ./install.sh               install or update pulseping
#   ./install.sh --service     also start it in the background at every login (systemd user service)
#   ./install.sh --uninstall   remove the program and the service
set -eu

here="$(cd "$(dirname "$0")" && pwd)"
bin="$HOME/.local/bin"
unit_dir="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"
service=0
uninstall=0

for arg in "$@"; do
  case "$arg" in
    --service) service=1 ;;
    --uninstall) uninstall=1 ;;
    -h|--help) sed -n '2,6p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "install.sh: unknown option $arg (try --help)" >&2; exit 2 ;;
  esac
done

has_systemd() { command -v systemctl >/dev/null 2>&1 && systemctl --user show-environment >/dev/null 2>&1; }

if [ "$uninstall" = 1 ]; then
  if has_systemd && [ -f "$unit_dir/pulseping.service" ]; then
    systemctl --user disable --now pulseping.service 2>/dev/null || true
    rm -f "$unit_dir/pulseping.service"
    systemctl --user daemon-reload
    echo "Removed the pulseping service."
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
echo "Installed $bin/pulseping ($("$bin/pulseping" --version))."

case ":$PATH:" in
  *":$bin:"*) ;;
  *) echo "Note: $bin isn't on your PATH yet. Log out and back in, or add this to ~/.profile:"
     echo "  export PATH=\"\$HOME/.local/bin:\$PATH\"" ;;
esac

if [ "$service" = 1 ]; then
  if ! has_systemd; then
    echo "install.sh: systemd user services aren't available here, so the service wasn't set up." >&2
    echo "Run pulseping -q in a terminal instead, or add it to your desktop's startup apps." >&2
    exit 1
  fi
  mkdir -p "$unit_dir"
  install -m 644 "$here/pulseping.service" "$unit_dir/pulseping.service"
  systemctl --user daemon-reload
  systemctl --user enable --now pulseping.service
  echo "The pulseping service is running and will start at every login."
  echo "  Status:  systemctl --user status pulseping"
  echo "  Log:     journalctl --user -u pulseping -f"
  echo "  Change:  systemctl --user edit pulseping   (e.g. a different target or interval)"
  echo "  Stop:    systemctl --user disable --now pulseping"
fi
