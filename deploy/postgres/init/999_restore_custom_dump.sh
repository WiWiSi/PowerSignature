#!/bin/sh
set -eu

find_single_dump() {
  pattern="$1"
  set -- /docker-entrypoint-initdb.d/$pattern
  if [ "$1" = "/docker-entrypoint-initdb.d/$pattern" ]; then
    return 1
  fi
  printf '%s\n' "$1"
}

custom_dump=""
if dump_file="$(find_single_dump '*.dump')"; then
  custom_dump="$dump_file"
elif dump_file="$(find_single_dump '*.backup')"; then
  custom_dump="$dump_file"
fi

if [ -z "$custom_dump" ]; then
  echo "No custom PostgreSQL dump found, skipping pg_restore."
  return 0 2>/dev/null || exit 0
fi

echo "Restoring PostgreSQL custom dump: $custom_dump"
pg_restore \
  --clean \
  --if-exists \
  --no-owner \
  --no-privileges \
  --username="$POSTGRES_USER" \
  --dbname="$POSTGRES_DB" \
  "$custom_dump"
