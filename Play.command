#!/bin/bash
set -eu
cd "$(dirname "$0")"
export PATH="/opt/homebrew/bin:/usr/local/bin:$PATH"
if [[ -f Unity/Build/Web/Build/Web.wasm ]]; then
  python3 deploy/release.py prepare
else
  bash scripts/unity.sh Build
fi
url="http://127.0.0.1:4182/"
if curl -fsS --max-time 2 "$url" 2>/dev/null | grep -q 'Lost Drive ·'; then
  open "$url"
  exit
fi
if node -e 'process.exit(+process.versions.node.split(".")[0] >= 22 ? 0 : 1)' 2>/dev/null && [[ -d server/node_modules/mongodb ]]; then
  node server/start.mjs --preview &
else
  python3 -m http.server 4182 --bind 127.0.0.1 --directory Unity/Build/Web &
fi
server=$!
trap 'kill "$server" 2>/dev/null || true' EXIT
for i in {1..50}; do
  if curl -fsS --max-time 1 "$url" 2>/dev/null | grep -q 'Lost Drive ·'; then
    open "$url"
    echo "Игра запущена. Оставь это окно открытым, пока играешь."
    wait "$server"
    exit
  fi
  sleep .15
done
echo "Не удалось запустить игру на порту 4182."
exit 1
