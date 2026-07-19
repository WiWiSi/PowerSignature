import importlib
import json
import os
import sys
import threading
import time
import types
from unittest import mock

import pika
import pytest

from models import MatchResponse


def import_worker(monkeypatch):
    sys.modules.pop("worker", None)

    fake_pattern_loader = types.ModuleType("pattern_loader")
    fake_pattern_loader.load_patterns = mock.Mock(return_value=[])
    monkeypatch.setitem(sys.modules, "pattern_loader", fake_pattern_loader)

    return importlib.import_module("worker")


def create_test_connection_parameters():
    credentials = pika.PlainCredentials(
        os.getenv("RABBIT_USER", "python_worker"),
        os.getenv("RABBIT_PASSWORD", "Qwe123"),
    )
    return pika.ConnectionParameters(
        host=os.getenv("RABBIT_HOST", "localhost"),
        port=int(os.getenv("RABBIT_PORT", "5672")),
        virtual_host=os.getenv("RABBIT_VHOST", "/"),
        credentials=credentials,
    )


@pytest.mark.integration
@pytest.mark.test_info(
    title="Интеграционная проверка обмена через RabbitMQ",
    check="Проверяется реальная отправка сообщения в analysis.request и получение результата из analysis.response",
    input_data={
        "requestId": "req-integration-1",
        "processId": "proc-integration-1",
        "windowIndex": 0,
        "deviceId": "device-1",
        "sampleRateHz": 100,
        "count": 3,
        "values": [1.0, 1.1, 0.9],
    },
    expected_output={
        "requestId": "req-integration-1",
        "processId": "proc-integration-1",
        "windowIndex": 0,
        "predictedClass": "part_A",
        "isUnknown": False,
        "similarity": 0.9,
        "dtwDistance": 0.01,
        "bestPatternId": "pattern-1",
    },
    expected="Worker получает сообщение из реальной очереди analysis.request и публикует ответ в реальную очередь analysis.response",
    actual_success="Сообщение успешно обработано через RabbitMQ, ответ получен из analysis.response",
)
def test_rabbitmq_roundtrip(monkeypatch):
    if os.getenv("RUN_RABBITMQ_INTEGRATION") != "1":
        pytest.skip("Интеграционный тест запускается только при RUN_RABBITMQ_INTEGRATION=1")

    worker = import_worker(monkeypatch)

    expected_response = MatchResponse(
        requestId="req-integration-1",
        processId="proc-integration-1",
        windowIndex=0,
        predictedClass="part_A",
        isUnknown=False,
        similarity=0.9,
        dtwDistance=0.01,
        bestPatternId="pattern-1",
        bestSimilarityGap=0.2,
        matchedPatternsCount=1,
        method="dtw-phase-locked",
        candidates=[],
    )
    monkeypatch.setattr(
        worker,
        "build_match_response",
        mock.Mock(return_value=expected_response),
    )

    connection = pika.BlockingConnection(create_test_connection_parameters())
    channel = connection.channel()
    channel.queue_declare(queue=worker.REQUEST_QUEUE, durable=True)
    channel.queue_declare(queue=worker.RESPONSE_QUEUE, durable=True)
    channel.queue_purge(queue=worker.REQUEST_QUEUE)
    channel.queue_purge(queue=worker.RESPONSE_QUEUE)
    connection.close()

    worker_thread = threading.Thread(
        target=worker.run_worker,
        kwargs={"max_messages": 1},
        daemon=True,
    )
    worker_thread.start()
    time.sleep(1)

    request_body = {
        "requestId": "req-integration-1",
        "processId": "proc-integration-1",
        "windowIndex": 0,
        "deviceId": "device-1",
        "sampleRateHz": 100,
        "count": 3,
        "values": [1.0, 1.1, 0.9],
    }

    publisher_connection = pika.BlockingConnection(create_test_connection_parameters())
    publisher_channel = publisher_connection.channel()
    publisher_channel.queue_declare(queue=worker.REQUEST_QUEUE, durable=True)
    publisher_channel.basic_publish(
        exchange="",
        routing_key=worker.REQUEST_QUEUE,
        body=json.dumps(request_body).encode("utf-8"),
        properties=pika.BasicProperties(delivery_mode=2),
    )
    publisher_connection.close()

    deadline = time.time() + 10
    response_body = None
    response_connection = pika.BlockingConnection(create_test_connection_parameters())
    response_channel = response_connection.channel()
    response_channel.queue_declare(queue=worker.RESPONSE_QUEUE, durable=True)

    while time.time() < deadline:
        method_frame, properties, body = response_channel.basic_get(
            queue=worker.RESPONSE_QUEUE,
            auto_ack=True,
        )
        if method_frame is not None:
            response_body = body
            break
        time.sleep(0.2)

    response_connection.close()

    assert response_body is not None, (
        "Не удалось получить ответ из очереди analysis.response за 10 секунд"
    )

    response_data = json.loads(response_body.decode("utf-8"))
    assert response_data["requestId"] == "req-integration-1"
    assert response_data["processId"] == "proc-integration-1"
    assert response_data["windowIndex"] == 0
    assert response_data["predictedClass"] == "part_A"
    assert response_data["isUnknown"] is False
    assert response_data["bestPatternId"] == "pattern-1"
    assert response_data["similarity"] == 0.9

    worker_thread.join(timeout=5)
    assert not worker_thread.is_alive(), (
        "Worker thread не завершился после обработки одного сообщения"
    )
