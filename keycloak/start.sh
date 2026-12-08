#!/bin/sh
# Локальний постачальник OpenID Connect (Keycloak) для лабораторної №3.
# Realm kpz (ролі, клієнти, тестові користувачі) імпортується з kpz-realm.json.
# KC_HOSTNAME фіксує issuer: маркери мають iss http://localhost:8080/realms/kpz,
# навіть якщо їх отримано через host.docker.internal (k6 у контейнері).
set -e
cd "$(dirname "$0")"
docker rm -f kpz-keycloak >/dev/null 2>&1 || true
docker run -d --name kpz-keycloak -p 8080:8080 \
  -e KC_HOSTNAME=http://localhost:8080 \
  -e KC_HTTP_ENABLED=true \
  -e KC_BOOTSTRAP_ADMIN_USERNAME=admin \
  -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin \
  -v "$PWD/kpz-realm.json:/opt/keycloak/data/import/kpz-realm.json:ro" \
  quay.io/keycloak/keycloak:26.4 start-dev --import-realm
