#!/usr/bin/env bash
# Instala (o actualiza) el servicio en segundo plano de CloudSave como servicio de
# usuario de systemd. No necesita sudo.
#
#   ./deploy/linux/install-worker.sh
#
# Después:
#   systemctl --user status cloudsave       estado
#   journalctl --user -u cloudsave -f       log en directo
#   ./deploy/linux/uninstall-worker.sh      desinstalar
set -euo pipefail

REPO="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
DEST="${CLOUDSAVE_WORKER_DIR:-$HOME/.local/lib/cloudsave-worker}"
UNIT_DIR="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"
UNIT="$UNIT_DIR/cloudsave.service"

# dotnet: el del PATH o el instalado en ~/.dotnet
DOTNET="${DOTNET:-$(command -v dotnet || true)}"
[[ -z "$DOTNET" && -x "$HOME/.dotnet/dotnet" ]] && DOTNET="$HOME/.dotnet/dotnet"
if [[ -z "$DOTNET" || ! -x "$DOTNET" ]]; then
    echo "No se encuentra 'dotnet'. Instala el SDK de .NET 8 (p. ej. 'sudo pacman -S dotnet-sdk-8.0')." >&2
    exit 1
fi
DOTNET="$(readlink -f "$DOTNET")"
DOTNET_ROOT="$(dirname "$DOTNET")"

if ! "$DOTNET" --list-runtimes | grep -q '^Microsoft.NETCore.App 8\.'; then
    echo "Falta el runtime de .NET 8 en $DOTNET_ROOT." >&2
    exit 1
fi

# Si ya está en marcha, se para antes de sobrescribir sus archivos
if systemctl --user is-active --quiet cloudsave.service 2>/dev/null; then
    echo "→ Parando el servicio actual…"
    systemctl --user stop cloudsave.service
fi

echo "→ Compilando en $DEST…"
"$DOTNET" publish "$REPO/src/CloudSave.Worker/CloudSave.Worker.csproj" \
    -c Release -o "$DEST" --nologo -v quiet

echo "→ Instalando $UNIT…"
mkdir -p "$UNIT_DIR"
sed -e "s|@DOTNET@|$DOTNET|g" \
    -e "s|@DOTNET_ROOT@|$DOTNET_ROOT|g" \
    -e "s|@DEST@|$DEST|g" \
    "$REPO/deploy/linux/cloudsave.service.in" > "$UNIT"

systemctl --user daemon-reload
systemctl --user enable --now cloudsave.service

echo
echo "✔ CloudSave instalado y en marcha."
systemctl --user --no-pager --lines=0 status cloudsave.service || true
echo
SETTINGS="${XDG_CONFIG_HOME:-$HOME/.config}/CloudSave/appsettings.json"
[[ -f "$SETTINGS" ]] || echo "⚠ Falta $SETTINGS (copia src/CloudSave.Desktop/appsettings.example.json y rellena las claves)."
echo "  Recuerda conectar Google Drive una vez desde la aplicación (botón «Conectar»)."
echo "  Log en directo:  journalctl --user -u cloudsave -f"
echo "  Para que funcione también sin haber iniciado sesión: loginctl enable-linger $USER"
