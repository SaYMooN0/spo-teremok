#!/bin/sh
set -eu

run() {
  step=$1
  shift
  if ! "$@" >/dev/null 2>&1; then
    printf 'infra: MinIO initialization failed at %s\n' "$step" >&2
    exit 1
  fi
}

if ! mc alias set objects http://minio:9000 "$MINIO_ROOT_USER" "$MINIO_ROOT_PASSWORD" >/dev/null 2>&1; then
  printf 'infra: Waiting for MinIO initialization access\n' >&2
  until mc alias set objects http://minio:9000 "$MINIO_ROOT_USER" "$MINIO_ROOT_PASSWORD" >/dev/null 2>&1; do
    sleep 2
  done
fi
run bucket mc mb --ignore-existing objects/teremok
run private-access mc anonymous set none objects/teremok
run service-user mc admin user add objects "$S3__AccessKey" "$S3__SecretKey"
run policy mc admin policy create objects teremok-app /teremok-policy.json
run policy-assignment mc admin policy attach objects teremok-app --user "$S3__AccessKey"
printf 'infra: MinIO bucket and access policy ready\n'
