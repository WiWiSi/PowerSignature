#!/bin/sh
set -eu

api="${RABBITMQ_MANAGEMENT_URL:-http://rabbitmq:15672/api}"
auth="${RABBITMQ_ADMIN_USER}:${RABBITMQ_ADMIN_PASSWORD}"

wait_for_api() {
  echo "Waiting for RabbitMQ management API..."
  until curl -fsS -u "$auth" "$api/overview" >/dev/null; do
    sleep 3
  done
}

put_json() {
  path="$1"
  data="$2"
  curl -fsS -u "$auth" \
    -H "content-type: application/json" \
    -X PUT "$api$path" \
    -d "$data" >/dev/null
}

ensure_binding() {
  source_name="$1"
  destination_name="$2"
  routing_key="$3"

  if curl -fsS -u "$auth" \
    "$api/bindings/%2F/e/$source_name/q/$destination_name" \
    | grep -F "\"routing_key\":\"$routing_key\"" >/dev/null; then
    return 0
  fi

  curl -fsS -u "$auth" \
    -H "content-type: application/json" \
    -X POST "$api/bindings/%2F/e/$source_name/q/$destination_name" \
    -d "{\"routing_key\":\"$routing_key\",\"arguments\":{}}" >/dev/null
}

wait_for_api

put_json "/vhosts/%2F" "{}"

put_json "/users/${DEVICE_RABBIT_USER}" "{\"password\":\"${DEVICE_RABBIT_PASSWORD}\",\"tags\":\"\"}"
put_json "/users/${BACKEND_RABBIT_USER}" "{\"password\":\"${BACKEND_RABBIT_PASSWORD}\",\"tags\":\"administrator\"}"
put_json "/users/${PYTHON_WORKER_RABBIT_USER}" "{\"password\":\"${PYTHON_WORKER_RABBIT_PASSWORD}\",\"tags\":\"\"}"

put_json "/permissions/%2F/${DEVICE_RABBIT_USER}" "{\"configure\":\"^$\",\"write\":\"^(amq\\\\.topic|stm_exchange)$\",\"read\":\"^$\"}"
put_json "/permissions/%2F/${BACKEND_RABBIT_USER}" "{\"configure\":\".*\",\"write\":\".*\",\"read\":\".*\"}"
put_json "/permissions/%2F/${PYTHON_WORKER_RABBIT_USER}" "{\"configure\":\".*\",\"write\":\".*\",\"read\":\".*\"}"

put_json "/topic-permissions/%2F/${DEVICE_RABBIT_USER}" "{\"exchange\":\"amq.topic\",\"write\":\"^stm\\\\..*\\\\.data$\",\"read\":\"^$\"}"
put_json "/topic-permissions/%2F/${BACKEND_RABBIT_USER}" "{\"exchange\":\"amq.topic\",\"write\":\"^stm\\\\..*\\\\.data$\",\"read\":\"^stm\\\\..*\\\\.data$\"}"
put_json "/topic-permissions/%2F/${DEVICE_RABBIT_USER}" "{\"exchange\":\"stm_exchange\",\"write\":\"^stm\\\\..*\\\\.data$\",\"read\":\"^$\"}"
put_json "/topic-permissions/%2F/${BACKEND_RABBIT_USER}" "{\"exchange\":\"stm_exchange\",\"write\":\"^stm\\\\..*\\\\.data$\",\"read\":\"^stm\\\\..*\\\\.data$\"}"

put_json "/queues/%2F/backend_queue" "{\"auto_delete\":false,\"durable\":true,\"arguments\":{}}"
put_json "/queues/%2F/analysis.request" "{\"auto_delete\":false,\"durable\":true,\"arguments\":{}}"
put_json "/queues/%2F/analysis.response" "{\"auto_delete\":false,\"durable\":true,\"arguments\":{}}"
put_json "/queues/%2F/patterns.update" "{\"auto_delete\":false,\"durable\":true,\"arguments\":{}}"

put_json "/exchanges/%2F/stm_exchange" "{\"type\":\"topic\",\"auto_delete\":false,\"durable\":true,\"internal\":false,\"arguments\":{}}"

ensure_binding "stm_exchange" "backend_queue" "stm.*.data"
ensure_binding "amq.topic" "backend_queue" "stm.*.data"

echo "RabbitMQ bootstrap completed."
