#!/bin/sh
set -eu

endpoint="${S3_ENDPOINT:-http://seaweedfs:8333}"

wait_for_s3() {
  echo "Waiting for SeaweedFS S3 API..."
  until aws --endpoint-url "$endpoint" s3api list-buckets >/dev/null 2>&1; do
    sleep 3
  done
}

ensure_bucket() {
  bucket_name="$1"
  if aws --endpoint-url "$endpoint" s3api head-bucket --bucket "$bucket_name" >/dev/null 2>&1; then
    return 0
  fi

  aws --endpoint-url "$endpoint" s3api create-bucket --bucket "$bucket_name" >/dev/null
}

put_keep() {
  bucket_name="$1"
  object_key="$2"
  tmp_file="$(mktemp)"
  aws --endpoint-url "$endpoint" s3api put-object \
    --bucket "$bucket_name" \
    --key "$object_key" \
    --body "$tmp_file" >/dev/null
  rm -f "$tmp_file"
}

wait_for_s3

ensure_bucket "$PATTERNS_BUCKET"
ensure_bucket "$WORKS_BUCKET"
put_keep "$PATTERNS_BUCKET" "patterns/.keep"
put_keep "$WORKS_BUCKET" "works/.keep"

echo "SeaweedFS bootstrap completed."
