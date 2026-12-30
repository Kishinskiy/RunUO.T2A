#!/usr/bin/env bash
set -euo pipefail

RELEASE_DIR="${1:-}"

if [ -z "$RELEASE_DIR" ] || [ ! -d "$RELEASE_DIR" ]; then
	echo "Usage: DEPLOY_HOST=... DEPLOY_USER=... DEPLOY_SSH_KEY=... $0 <release-dir>" >&2
	exit 1
fi

for required in DEPLOY_HOST DEPLOY_USER DEPLOY_SSH_KEY; do
	if [ -z "${!required:-}" ]; then
		echo "Missing required secret/environment variable: $required" >&2
		exit 1
	fi
done

DEPLOY_PORT="${DEPLOY_PORT:-22}"
DEPLOY_PATH="${DEPLOY_PATH:-/opt/runuo}"
DEPLOY_PATH="${DEPLOY_PATH%/}"
DEPLOY_SERVICE="${DEPLOY_SERVICE:-runuo}"
DEPLOY_HEALTHCHECK_DELAY="${DEPLOY_HEALTHCHECK_DELAY:-10}"
DEPLOY_RESTART_CMD="${DEPLOY_RESTART_CMD:-}"
DEPLOY_HEALTHCHECK_CMD="${DEPLOY_HEALTHCHECK_CMD:-}"

if ! [[ "$DEPLOY_PORT" =~ ^[0-9]+$ ]] || [ "$DEPLOY_PORT" -lt 1 ] || [ "$DEPLOY_PORT" -gt 65535 ]; then
	echo "Invalid DEPLOY_PORT: $DEPLOY_PORT" >&2
	exit 1
fi

if [ -z "$DEPLOY_PATH" ]; then
	echo "Invalid DEPLOY_PATH" >&2
	exit 1
fi

SSH_DIR="$(mktemp -d "${TMPDIR:-/tmp}/runuo-deploy.XXXXXX")"
trap 'rm -rf "$SSH_DIR"' EXIT

chmod 700 "$SSH_DIR"
printf '%s\n' "$DEPLOY_SSH_KEY" | tr -d '\r' > "$SSH_DIR/deploy_key"
chmod 600 "$SSH_DIR/deploy_key"

if [ -n "${DEPLOY_KNOWN_HOSTS:-}" ]; then
	printf '%s\n' "$DEPLOY_KNOWN_HOSTS" | tr -d '\r' > "$SSH_DIR/known_hosts"
else
	ssh-keyscan -p "$DEPLOY_PORT" -H "$DEPLOY_HOST" > "$SSH_DIR/known_hosts" 2>/dev/null || true
fi

if [ ! -s "$SSH_DIR/known_hosts" ]; then
	echo "Unable to obtain SSH host key for $DEPLOY_HOST:$DEPLOY_PORT. Set DEPLOY_KNOWN_HOSTS secret." >&2
	exit 1
fi

ssh_base_opts=(
	-i "$SSH_DIR/deploy_key"
	-p "$DEPLOY_PORT"
	-o "UserKnownHostsFile=$SSH_DIR/known_hosts"
	-o StrictHostKeyChecking=yes
	-o BatchMode=yes
	-o IdentitiesOnly=yes
	-o ConnectTimeout=15
)

SSH_CMD="ssh -i '$SSH_DIR/deploy_key' -p '$DEPLOY_PORT' -o 'UserKnownHostsFile=$SSH_DIR/known_hosts' -o StrictHostKeyChecking=yes -o BatchMode=yes -o IdentitiesOnly=yes -o ConnectTimeout=15"
TARGET="${DEPLOY_USER}@${DEPLOY_HOST}"

shell_quote() {
	printf "'%s'" "$(printf '%s' "$1" | sed "s/'/'\\\\''/g")"
}

REMOTE_PATH_Q="$(shell_quote "$DEPLOY_PATH")"
SERVICE_Q="$(shell_quote "$DEPLOY_SERVICE")"

echo "==> Checking SSH access to ${TARGET}:${DEPLOY_PORT}"
ssh "${ssh_base_opts[@]}" "$TARGET" "mkdir -p $REMOTE_PATH_Q"

echo "==> Syncing release to ${TARGET}:${DEPLOY_PATH}"
# Saves, Backups, Logs, Export and Config/DataPath.cfg are runtime/host-specific
# and must never be overwritten or deleted by a deployment.
rsync -az --delete --delay-updates --human-readable \
	--exclude='/.git/' \
	--exclude='/.github/' \
	--exclude='/deploy/' \
	--exclude='/Saves/' \
	--exclude='/Backups/' \
	--exclude='/Logs/' \
	--exclude='/TazUO.app/' \
	--exclude='/Export/' \
	--exclude='/Scripts/obj/' \
	--exclude='/Server/obj/' \
	--exclude='/Scripts/Output/Scripts.CS.*' \
	--exclude='/Config/DataPath.cfg' \
	--exclude='*.log' \
	--exclude='.DS_Store' \
	-e "$SSH_CMD" \
	"$RELEASE_DIR/" "$TARGET:$DEPLOY_PATH/"

echo "==> Restarting server on remote host"
if [ -n "$DEPLOY_RESTART_CMD" ]; then
	ssh "${ssh_base_opts[@]}" "$TARGET" "set -e; cd $REMOTE_PATH_Q; $DEPLOY_RESTART_CMD"
else
	ssh "${ssh_base_opts[@]}" "$TARGET" "set -e; cd $REMOTE_PATH_Q; sudo systemctl restart $SERVICE_Q"
fi

if [ "$DEPLOY_HEALTHCHECK_DELAY" -gt 0 ] 2>/dev/null; then
	echo "==> Waiting ${DEPLOY_HEALTHCHECK_DELAY}s for server startup"
	sleep "$DEPLOY_HEALTHCHECK_DELAY"
fi

if [ -n "$DEPLOY_HEALTHCHECK_CMD" ]; then
	echo "==> Running remote healthcheck"
	ssh "${ssh_base_opts[@]}" "$TARGET" "set -e; cd $REMOTE_PATH_Q; $DEPLOY_HEALTHCHECK_CMD"
elif [ -z "$DEPLOY_RESTART_CMD" ]; then
	echo "==> Checking systemd service $DEPLOY_SERVICE"
	ssh "${ssh_base_opts[@]}" "$TARGET" "systemctl is-active --quiet $SERVICE_Q"
fi

echo "==> Deployment completed"
