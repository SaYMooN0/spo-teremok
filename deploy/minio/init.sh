#!/bin/sh
set -eu

until mc alias set objects http://minio:9000 "$MINIO_ROOT_USER" "$MINIO_ROOT_PASSWORD" >/dev/null 2>&1
do
  sleep 2
done
mc mb --ignore-existing objects/teremok
mc anonymous set none objects/teremok
mc admin user add objects "$S3__AccessKey" "$S3__SecretKey"
mc admin policy create objects teremok-app /teremok-policy.json
mc admin policy attach objects teremok-app --user "$S3__AccessKey"
