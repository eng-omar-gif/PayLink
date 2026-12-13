set -u

cd "$(dirname "$0")" || exit 1
TARGET="${1:-$(cat .previous_tag 2>/dev/null)}"
if [ -z "$TARGET" ]; then
  echo "No tag given and no .previous_tag file."
  exit 1
fi

echo "Rolling back to $TARGET"
sed -i "s/^IMAGE_TAG=.*/IMAGE_TAG=$TARGET/" .env
docker compose -f compose.deploy.yaml up -d --remove-orphans

for i in $(seq 1 30); do
  if curl -fsS "${HEALTH_URL:-http://localhost:8080/health}" > /dev/null 2>&1; then
    echo "Healthy on $TARGET."
    exit 0
  fi
  sleep 5
done

echo "Not healthy after the rollback. Run: docker compose -f compose.deploy.yaml logs api"
exit 1
