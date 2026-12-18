#!/usr/bin/env bash
# Desinstala el servicio de CloudSave. No borra tus datos (base de datos, copias,
# configuración ni la sesión de Google).
set -euo pipefail

DEST="${CLOUDSAVE_WORKER_DIR:-$HOME/.local/lib/cloudsave-worker}"
UNIT="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user/cloudsave.service"

systemctl --user disable --now cloudsave.service 2>/dev/null || true
rm -f "$UNIT"
systemctl --user daemon-reload
rm -rf "$DEST"

echo "✔ Servicio de CloudSave desinstalado (tus datos siguen en ~/.local/share/CloudSave)."
