set -u

NEW_TAG="${1:?Usage: deploy.sh <image-tag>}"
HEALTH_URL="${HEALTH_URL:-http://localhost:8080/health/ready}"
TRIES="${HEALTH_TRIES:-30}"
WAIT="${HEALTH_WAIT:-5}"
COMPOSE="docker compose -f compose.deploy.yaml"

cd "$(dirname "$0")" || exit 1

PREVIOUS_TAG=""
if [ -f .env ]; then
  PREVIOUS_TAG="$(grep '^IMAGE_TAG=' .env | cut -d= -f2)"
fi

set_tag() {
  if grep -q '^IMAGE_TAG=' .env; then
    sed -i "s/^IMAGE_TAG=.*/IMAGE_TAG=$1/" .env
  else
    echo "IMAGE_TAG=$1" >> .env
  fi
}

wait_until_healthy() {
  for i in $(seq 1 "$TRIES"); do
    if curl -fsS "$HEALTH_URL" > /dev/null 2>&1; then
      return 0
    fi
    echo "  waiting for $HEALTH_URL ($i/$TRIES)"
    sleep "$WAIT"
  done
  return 1
}

echo "Deploying tag $NEW_TAG (previous: ${PREVIOUS_TAG:-none})"
echo "$PREVIOUS_TAG" > .previous_tag
set_tag "$NEW_TAG"

$COMPOSE pull || { echo "Could not pull the images."; set_tag "$PREVIOUS_TAG"; exit 1; }
$COMPOSE up -d --remove-orphans

if wait_until_healthy; then
  echo "Deployed $NEW_TAG. The API is healthy."
  exit 0
fi

echo "The API did not become healthy."
if [ -n "$PREVIOUS_TAG" ]; then
  echo "Rolling back to $PREVIOUS_TAG"
  set_tag "$PREVIOUS_TAG"
  $COMPOSE up -d --remove-orphans
  if wait_until_healthy; then
    echo "Rolled back to $PREVIOUS_TAG. The API is healthy again."
  else
    echo "The rollback is not healthy either. Look at: $COMPOSE logs api"
  fi
else
  echo "There is no previous tag to go back to."
fi

exit 1
