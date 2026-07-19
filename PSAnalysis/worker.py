import json
import os
import time
from typing import List

import pika

import config
from models import MatchRequest, MatchResponse, Pattern
from pattern_loader import load_patterns
from dtw_utils import match_against_pattern_window


RABBIT_HOST = os.getenv("RABBIT_HOST", "localhost")
RABBIT_PORT = int(os.getenv("RABBIT_PORT", "5672"))
RABBIT_VHOST = os.getenv("RABBIT_VHOST", "/")

RABBIT_USER = os.getenv("RABBIT_USER", "python_worker")
RABBIT_PASSWORD = os.getenv("RABBIT_PASSWORD", "Qwe123")
RABBIT_HEARTBEAT = int(os.getenv("RABBIT_HEARTBEAT", "600"))
RABBIT_BLOCKED_CONNECTION_TIMEOUT = int(os.getenv("RABBIT_BLOCKED_CONNECTION_TIMEOUT", "300"))
RABBIT_SOCKET_TIMEOUT = int(os.getenv("RABBIT_SOCKET_TIMEOUT", "10"))
RABBIT_CONNECTION_ATTEMPTS = int(os.getenv("RABBIT_CONNECTION_ATTEMPTS", "3"))
RABBIT_RETRY_DELAY = int(os.getenv("RABBIT_RETRY_DELAY", "5"))
RABBIT_RECONNECT_DELAY = int(os.getenv("RABBIT_RECONNECT_DELAY", "5"))

REQUEST_QUEUE = "analysis.request"
RESPONSE_QUEUE = "analysis.response"
PATTERNS_UPDATE_QUEUE = "patterns.update"

UNKNOWN_THRESHOLD = 0.55
GAP_THRESHOLD = 0.08
LOW_SIMILARITY_FLOOR = 0.35
STRONG_GAP_THRESHOLD = 0.25
TOP_K = 3
INDEX_TOLERANCE = 2


PATTERNS_CACHE = load_patterns()


def reload_patterns() -> List[Pattern]:
    global PATTERNS_CACHE

    patterns = load_patterns()
    PATTERNS_CACHE = patterns

    print(f"Reloaded patterns: {len(PATTERNS_CACHE)}")
    print("Pattern IDs:", ", ".join(p.patternId for p in PATTERNS_CACHE))

    return PATTERNS_CACHE


def create_connection_parameters() -> pika.ConnectionParameters:
    credentials = pika.PlainCredentials(RABBIT_USER, RABBIT_PASSWORD)
    return pika.ConnectionParameters(
        host=RABBIT_HOST,
        port=RABBIT_PORT,
        virtual_host=RABBIT_VHOST,
        credentials=credentials,
        heartbeat=RABBIT_HEARTBEAT,
        blocked_connection_timeout=RABBIT_BLOCKED_CONNECTION_TIMEOUT,
        socket_timeout=RABBIT_SOCKET_TIMEOUT,
        connection_attempts=RABBIT_CONNECTION_ATTEMPTS,
        retry_delay=RABBIT_RETRY_DELAY
    )

def build_match_response(req: MatchRequest) -> MatchResponse:
    candidates = []

    for pattern in PATTERNS_CACHE:
        if req.sampleRateHz != pattern.sampleRateHz:
            continue

        if req.count != pattern.count:
            continue

        candidate = match_against_pattern_window(
            input_values=req.values,
            pattern=pattern,
            window_index=req.windowIndex,
            index_tolerance=INDEX_TOLERANCE
        )

        if candidate is not None:
            candidates.append(candidate)

    if not candidates:
        return MatchResponse(
            requestId=req.requestId,
            processId=req.processId,
            windowIndex=req.windowIndex,
            predictedClass="unknown",
            isUnknown=True,
            similarity=0.0,
            dtwDistance=999999.0,
            bestPatternId=None,
            bestSimilarityGap=0.0,
            matchedPatternsCount=0,
            method="dtw-current-envelope",
            candidates=[]
        )

    candidates.sort(key=lambda x: x.dtwDistance)
    top_candidates = candidates[:TOP_K]

    best = top_candidates[0]
    second_similarity = top_candidates[1].similarity if len(top_candidates) > 1 else 0.0
    gap = best.similarity - second_similarity

    if best.similarity < UNKNOWN_THRESHOLD:
        
        rescued_known = best.similarity >= LOW_SIMILARITY_FLOOR and gap >= STRONG_GAP_THRESHOLD
        is_unknown = not rescued_known
    else:
        is_unknown = gap < GAP_THRESHOLD

    method = "dtw-current-envelope"
    predicted_class = "unknown" if is_unknown else best.className
    best_pattern_id = None if is_unknown else best.patternId
    out_similarity = best.similarity

    return MatchResponse(
        requestId=req.requestId,
        processId=req.processId,
        windowIndex=req.windowIndex,
        predictedClass=predicted_class,
        isUnknown=is_unknown,
        similarity=out_similarity,
        dtwDistance=best.dtwDistance,
        bestPatternId=best_pattern_id,
        bestSimilarityGap=gap,
        matchedPatternsCount=len(candidates),
        method=method,
        currentRms=best.currentRms,
        envelopeMean=best.envelopeMean,
        envelopePeak=best.envelopePeak,
        envelopeMax=best.envelopeMax,
        envelopeP95=best.envelopeP95,
        amplitudeDistance=best.amplitudeDistance,
        candidates=top_candidates
    )


def handle_message(ch, method, properties, body) -> None:
    try:
        raw = body.decode("utf-8")
        print("====================================")
        print("PYTHON received request:")
        print(raw)

        req_dict = json.loads(raw)
        req = MatchRequest(**req_dict)

        response = build_match_response(req)
        response_json = response.model_dump_json()

        ch.basic_publish(
            exchange="",
            routing_key=RESPONSE_QUEUE,
            body=response_json.encode("utf-8"),
            properties=pika.BasicProperties(delivery_mode=2)
        )

        print("PYTHON sent response:")
        print(response_json)

        ch.basic_ack(delivery_tag=method.delivery_tag)

    except Exception as ex:
        print("PYTHON worker error:", ex)
        ch.basic_nack(delivery_tag=method.delivery_tag, requeue=False)


def handle_patterns_update(ch, method, properties, body) -> None:
    try:
        raw = body.decode("utf-8")
        print("====================================")
        print("PYTHON received patterns update event:")
        print(raw)

        event = json.loads(raw)
        event_type = event.get("type")

        if event_type != "patterns_update":
            raise ValueError(f"Unsupported patterns update event type: {event_type}")

        reload_patterns()
        ch.basic_ack(delivery_tag=method.delivery_tag)

    except Exception as ex:
        print("PYTHON patterns update error:", ex)
        ch.basic_nack(delivery_tag=method.delivery_tag, requeue=False)


def run_worker(max_messages: int | None = None) -> None:
    connection = pika.BlockingConnection(create_connection_parameters())
    channel = connection.channel()
    channel.queue_declare(queue=REQUEST_QUEUE, durable=True)
    channel.queue_declare(queue=RESPONSE_QUEUE, durable=True)
    channel.queue_declare(queue=PATTERNS_UPDATE_QUEUE, durable=True)
    processed_messages = 0

    if max_messages is not None:
        channel.confirm_delivery()

    if max_messages is None:
        request_callback = handle_message
        patterns_update_callback = handle_patterns_update
    else:
        def wrap_callback(callback):
            def on_message_callback(ch, method, properties, body):
                nonlocal processed_messages

                callback(ch, method, properties, body)
                processed_messages += 1

                if processed_messages >= max_messages:
                    connection.sleep(0.1)
                    ch.stop_consuming()

            return on_message_callback

        request_callback = wrap_callback(handle_message)
        patterns_update_callback = wrap_callback(handle_patterns_update)

    channel.basic_qos(prefetch_count=1)
    channel.basic_consume(queue=REQUEST_QUEUE, on_message_callback=request_callback)
    channel.basic_consume(
        queue=PATTERNS_UPDATE_QUEUE,
        on_message_callback=patterns_update_callback,
    )

    print("Python DTW worker is waiting for messages...")
    try:
        channel.start_consuming()
    finally:
        if connection.is_open:
            connection.close()


def main():
    print(f"Loaded patterns: {len(PATTERNS_CACHE)}")
    print("Pattern IDs:", ", ".join(p.patternId for p in PATTERNS_CACHE))

    while True:
        try:
            print(
                "Connecting to RabbitMQ "
                f"{RABBIT_HOST}:{RABBIT_PORT} vhost={RABBIT_VHOST} "
                f"heartbeat={RABBIT_HEARTBEAT}s"
            )
            run_worker()
        except KeyboardInterrupt:
            print("Worker stopped by user.")
            break
        except (
            pika.exceptions.AMQPConnectionError,
            pika.exceptions.StreamLostError,
            ConnectionResetError,
            OSError,
        ) as ex:
            print(f"RabbitMQ connection lost: {ex}")
            print(f"Reconnecting in {RABBIT_RECONNECT_DELAY} seconds...")
            time.sleep(RABBIT_RECONNECT_DELAY)


if __name__ == "__main__":
    main()
