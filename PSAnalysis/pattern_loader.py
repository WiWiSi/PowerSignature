import json
import os
from typing import List

import boto3
from botocore.config import Config

from models import Pattern


S3_ENDPOINT = os.getenv("S3_ENDPOINT", "http://localhost:8333")
S3_ACCESS_KEY = os.getenv("S3_ACCESS_KEY", "patternsadmin")
S3_SECRET_KEY = os.getenv("S3_SECRET_KEY", "patternssecret123")
S3_BUCKET = os.getenv("S3_BUCKET", "patterns")
S3_REGION = os.getenv("S3_REGION", "us-east-1")


def create_s3_client():
    return boto3.client(
        "s3",
        endpoint_url=S3_ENDPOINT,
        aws_access_key_id=S3_ACCESS_KEY,
        aws_secret_access_key=S3_SECRET_KEY,
        region_name=S3_REGION,
        config=Config(s3={"addressing_style": "path"}),
    )


def load_patterns() -> List[Pattern]:
    patterns: List[Pattern] = []
    s3 = create_s3_client()

    continuation_token = None

    while True:
        params = {
            "Bucket": S3_BUCKET,
            "MaxKeys": 1000,
        }

        if continuation_token:
            params["ContinuationToken"] = continuation_token

        response = s3.list_objects_v2(**params)

        for obj in response.get("Contents", []):
            key = obj["Key"]

            if not key.endswith(".json"):
                continue

            file_obj = s3.get_object(Bucket=S3_BUCKET, Key=key)
            raw_bytes = file_obj["Body"].read()
            data = json.loads(raw_bytes.decode("utf-8"))
            if "inputUnit" not in data and "unit" in data:
                data["inputUnit"] = data["unit"]

            patterns.append(Pattern(**data))

        if not response.get("IsTruncated"):
            break

        continuation_token = response.get("NextContinuationToken")

    return patterns
