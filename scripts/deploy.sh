#!/usr/bin/env bash
set -euo pipefail

image="${1:?Usage: deploy.sh IMAGE_REFERENCE}"
container_name="tangyuan-backend"
compose_file="/opt/1panel/docker/compose/tangyuan/docker-compose.yml"
env_file="/opt/tangyuan/app.env"
health_port="${TANGYUAN_HEALTH_PORT:-8081}"

test -s "$env_file"
test -s "$compose_file"

# 拉取成功后才重建容器；为网络抖动设置超时与指数退避重试。
pull_attempts=5
pull_timeout=180
retry_delay=10
for ((attempt = 1; attempt <= pull_attempts; attempt++)); do
  echo "Pulling $image (attempt $attempt/$pull_attempts, timeout ${pull_timeout}s)"
  if timeout --kill-after=10s "${pull_timeout}s" docker pull "$image"; then
    break
  else
    pull_status=$?
    echo "Image pull failed (exit $pull_status)." >&2
  fi
  if [ "$attempt" -eq "$pull_attempts" ]; then
    echo 'Image pull failed after all attempts; existing container was not changed.' >&2
    exit 1
  fi
  echo "Retrying in ${retry_delay}s..."
  sleep "$retry_delay"
  retry_delay=$((retry_delay * 2))
done

compose_backup="$(mktemp)"
cp "$compose_file" "$compose_backup"

rollback() {
  trap - ERR
  docker logs --tail 100 "$container_name" || true
  cp "$compose_backup" "$compose_file"
  rm -f "$compose_backup"
  docker compose -f "$compose_file" up -d --force-recreate || true
  exit 1
}
trap rollback ERR

python3 - "$compose_file" "$image" <<'PY'
import re, sys
path, new_image = sys.argv[1], sys.argv[2]
with open(path, "r", encoding="utf-8") as f:
    content = f.read()
updated, count = re.subn(
    r"^(\s*image:\s*).*$",
    lambda m: f"{m.group(1)}{new_image}",
    content,
    count=1,
    flags=re.MULTILINE,
)
if count != 1:
    raise SystemExit("Failed to update image line in docker-compose.yml")
with open(path, "w", encoding="utf-8") as f:
    f.write(updated)
PY

docker compose -f "$compose_file" up -d --force-recreate

# 探测 127.0.0.1:${health_port}/health/check 返回 200，不依赖宿主机 curl。
ready=false
for attempt in {1..60}; do
  if timeout 3 bash -c "
    exec 3<>/dev/tcp/127.0.0.1/${health_port}
    printf 'GET /health/check HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n' >&3
    IFS= read -r status <&3
    [[ \"\$status\" == HTTP/*' 200 '* ]]
  " 2>/dev/null; then
    ready=true
    break
  fi
  sleep 2
done

if [ "$ready" != true ]; then
  echo 'New container did not become ready; rolling back to previous compose revision.' >&2
  false
fi

trap - ERR
rm -f "$compose_backup"
docker image prune -f >/dev/null 2>&1 || true
echo "Deployed $image"
