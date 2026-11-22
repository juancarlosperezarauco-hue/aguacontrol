#!/usr/bin/env bash
set -euo pipefail

# A single-file bind mount can still point at an older inode after a host-side
# replacement. Validate and reload an explicit snapshot instead of that mount.
container="${1:-vestidor18-proxy-1}"
config="${2:-/opt/vestidor18-repo/infra/vm/Caddyfile}"
test -f "$config"
docker cp "$config" "$container:/tmp/aquacontrol-Caddyfile"
docker exec "$container" caddy validate --config /tmp/aquacontrol-Caddyfile --adapter caddyfile
docker exec "$container" caddy reload --config /tmp/aquacontrol-Caddyfile --adapter caddyfile
