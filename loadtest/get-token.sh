#!/bin/sh
# Маркер доступу тестового користувача (лише локальний Keycloak, клієнт kpz-test-cli з password grant).
# Використання: ./get-token.sh dispatcher1
curl -s -X POST http://localhost:8080/realms/kpz/protocol/openid-connect/token \
  -d grant_type=password -d client_id=kpz-test-cli -d "username=${1:-dispatcher1}" -d "password=${KPZ_TEST_PASSWORD:-Kpz-Lab3-2026}" \
  | python3 -c "import json,sys; print(json.load(sys.stdin)['access_token'])"
