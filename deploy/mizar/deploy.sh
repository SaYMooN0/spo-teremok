#!/usr/bin/env bash
set -Eeuo pipefail

cd "$HOME/spo-teremok"
umask 077
compose=(docker compose -f compose.yaml -f compose.mizar.yaml --profile dev)
domain=teremok.gray-advantage.ru

log() {
    printf '%s\n' "$*"
    logger -t teremok-deploy -- "$*" || true
}
smoke() {
    "${compose[@]}" exec -T frontend node -e '
        fetch("http://127.0.0.1:3000/health", {signal: AbortSignal.timeout(5000)})
            .then(response => { if (!response.ok) process.exitCode = 1 })
            .catch(() => { process.exitCode = 1 })
    ' || return
    local status
    status=$(curl --noproxy '*' --fail --silent --show-error --max-time 10 --output /dev/null \
        --write-out '%{http_code}' --resolve "$domain:443:127.0.0.1" "https://$domain/works") || return
    [[ "$status" == 200 ]]
}
case "${1:-}" in
    --actions)
        requested=${SSH_ORIGINAL_COMMAND:-}
        [[ "$requested" =~ ^[0-9a-f]{40}$ ]] || {
            log "Expected a full Git commit SHA."
            exit 2
        }
        ;;
    --redeploy) requested= ;;
    *) log "Usage: $0 --actions | --redeploy"; exit 2 ;;
esac

git diff --quiet && git diff --cached --quiet || {
    log "Deployment checkout has tracked changes."
    exit 1
}
current=$(git rev-parse HEAD)
git fetch --quiet --no-tags origin refs/heads/prod
candidate=$(git rev-parse FETCH_HEAD)

if [[ -n "$requested" && "$requested" != "$candidate" ]]; then
    if git merge-base --is-ancestor "$requested" "$candidate" 2>/dev/null; then
        log "Skipped $requested because prod has advanced to $candidate."
        exit 0
    fi
    log "Requested revision $requested is not the current prod head."
    exit 1
fi

if [[ "$candidate" == "$current" && "${1:-}" != --redeploy ]]; then
    smoke
    log "Already deployed $current. HTTPS checks passed."
    exit
fi
git merge-base --is-ancestor "$current" "$candidate" || {
    log "Refusing to deploy $candidate because it is not a fast-forward from $current."
    exit 1
}
# Use running image IDs. The build may replace their usual Compose tags.
build_services=$("${compose[@]}" config --format json | python3 -c '
import json, sys
config = json.load(sys.stdin)
project = config["name"]
for service, spec in config["services"].items():
    if "build" in spec and not spec.get("profiles"):
        print(service, spec.get("image", f"{project}-{service}"))
')
declare -A previous_images
while read -r service image; do
    [[ -n "$service" ]] || continue
    container=$("${compose[@]}" ps --all --quiet "$service")
    [[ -n "$container" ]] || continue
    previous_images["$image"]=$(docker inspect --format '{{.Image}}' "$container")
    docker image tag "${previous_images[$image]}" "teremok-rollback:$service"
done <<< "$build_services"

rollback() {
    local status=$?
    (( status != 0 )) || return 0
    trap - EXIT INT TERM
    set +e
    log "Release $candidate failed. Restoring $current."
    local restored=0 image
    git switch --quiet --detach "$current" || restored=1
    for image in "${!previous_images[@]}"; do
        docker image tag "${previous_images[$image]}" "$image" || restored=1
    done
    if (( restored == 0 )) &&
        "${compose[@]}" up -d --no-build --wait --wait-timeout 180 &&
        smoke; then
        log "Restored $current and verified HTTPS."
    else
        log "Rollback needs operator attention."
    fi
    exit "$status"
}
trap rollback EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

log "Deploying $candidate from $current."
git switch --quiet --detach "$candidate"
"${compose[@]}" config --quiet
"${compose[@]}" build
"${compose[@]}" up -d --no-build --wait --wait-timeout 180
smoke
log "Deployed $candidate. Compose health and HTTPS checks passed."
