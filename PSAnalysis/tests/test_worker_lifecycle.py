import importlib
import json
import sys
import types
from unittest import mock

import pytest

from models import MatchResponse


def import_worker(monkeypatch):
    sys.modules.pop("worker", None)

    fake_pattern_loader = types.ModuleType("pattern_loader")
    fake_pattern_loader.load_patterns = mock.Mock(return_value=[])
    monkeypatch.setitem(sys.modules, "pattern_loader", fake_pattern_loader)

    return importlib.import_module("worker")


@pytest.mark.test_info(
    title="Проверка формирования параметров подключения",
    check="Проверяется использование переменных окружения RabbitMQ при создании параметров подключения",
    input_data=[
        "RABBIT_HOST=rabbit.test",
        "RABBIT_PORT=5679",
        "RABBIT_VHOST=/analysis",
        "RABBIT_USER=svc_user",
        "RABBIT_PASSWORD=svc_pass",
    ],
    expected_output=[
        "host=rabbit.test",
        "port=5679",
        "virtual_host=/analysis",
        "credentials=(svc_user, svc_pass)",
    ],
    expected="Параметры подключения и учётные данные формируются из переменных окружения",
    actual_success="Параметры подключения сформированы из переменных окружения RabbitMQ",
)
def test_create_connection_parameters_uses_env(monkeypatch):
    monkeypatch.setenv("RABBIT_HOST", "rabbit.test")
    monkeypatch.setenv("RABBIT_PORT", "5679")
    monkeypatch.setenv("RABBIT_VHOST", "/analysis")
    monkeypatch.setenv("RABBIT_USER", "svc_user")
    monkeypatch.setenv("RABBIT_PASSWORD", "svc_pass")

    worker = import_worker(monkeypatch)

    connection_parameters_mock = mock.Mock(name="ConnectionParameters")
    plain_credentials_mock = mock.Mock(name="PlainCredentials", return_value="creds")
    monkeypatch.setattr(worker.pika, "ConnectionParameters", connection_parameters_mock)
    monkeypatch.setattr(worker.pika, "PlainCredentials", plain_credentials_mock)

    worker.create_connection_parameters()

    plain_credentials_mock.assert_called_once_with("svc_user", "svc_pass")
    connection_parameters_mock.assert_called_once()
    _, kwargs = connection_parameters_mock.call_args
    assert kwargs["host"] == "rabbit.test"
    assert kwargs["port"] == 5679
    assert kwargs["virtual_host"] == "/analysis"
    assert kwargs["credentials"] == "creds"


@pytest.mark.test_info(
    title="Проверка подписки на очередь и запуска worker",
    check="Проверяется создание канала, объявление очередей, установка QoS, подписка на analysis.request и запуск ожидания сообщений",
    input_data=[
        "BlockingConnection замокан",
        "create_connection_parameters() возвращает params",
        "channel.start_consuming() замокан",
    ],
    expected_output=[
        "Создан канал RabbitMQ",
        "Объявлены очереди analysis.request и analysis.response с durable=True",
        "Установлен basic_qos(prefetch_count=1)",
        "Создана подписка на analysis.request",
        "Запущен start_consuming()",
    ],
    expected="Очереди analysis.request и analysis.response объявлены, подписка создана, start_consuming запущен",
    actual_success="Очереди объявлены, подписка создана, ожидание сообщений запущено",
)
def test_run_worker_declares_queues_and_starts_consuming(monkeypatch):
    worker = import_worker(monkeypatch)

    channel = mock.Mock()
    connection = mock.Mock()
    connection.channel.return_value = channel
    connection.is_open = False

    blocking_connection_mock = mock.Mock(return_value=connection)
    monkeypatch.setattr(worker.pika, "BlockingConnection", blocking_connection_mock)
    monkeypatch.setattr(worker, "create_connection_parameters", mock.Mock(return_value="params"))

    worker.run_worker()

    connection.channel.assert_called_once_with()
    channel.queue_declare.assert_any_call(queue="analysis.request", durable=True)
    channel.queue_declare.assert_any_call(queue="analysis.response", durable=True)
    channel.queue_declare.assert_any_call(queue="patterns.update", durable=True)
    channel.basic_qos.assert_called_once_with(prefetch_count=1)
    channel.basic_consume.assert_any_call(
        queue="analysis.request",
        on_message_callback=worker.handle_message,
    )
    channel.basic_consume.assert_any_call(
        queue="patterns.update",
        on_message_callback=worker.handle_patterns_update,
    )
    channel.start_consuming.assert_called_once_with()


@pytest.mark.test_info(
    title="Проверка успешной обработки сообщения",
    check="Проверяется публикация ответа в analysis.response и подтверждение сообщения через basic_ack",
    input_data={
        "requestId": "req-1",
        "processId": "proc-1",
        "windowIndex": 0,
        "deviceId": "device-1",
        "sampleRateHz": 100,
        "count": 3,
        "values": [1.0, 1.1, 0.9],
    },
    expected_output={
        "requestId": "req-1",
        "processId": "proc-1",
        "windowIndex": 0,
        "predictedClass": "part_A",
        "isUnknown": False,
        "similarity": 0.9,
        "dtwDistance": 0.01,
        "bestPatternId": "pattern-1",
    },
    expected="Worker публикует корректный JSON-ответ в analysis.response, вызывает basic_ack и не вызывает basic_nack",
    actual_success="Корректный ответ опубликован в очередь analysis.response, сообщение подтверждено через basic_ack",
)
def test_handle_message_success_publishes_response_and_acks(monkeypatch):
    worker = import_worker(monkeypatch)

    input_message = {
        "requestId": "req-1",
        "processId": "proc-1",
        "windowIndex": 0,
        "deviceId": "device-1",
        "sampleRateHz": 100,
        "count": 3,
        "values": [1.0, 1.1, 0.9],
    }
    expected_response = MatchResponse(
        requestId="req-1",
        processId="proc-1",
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

    channel = mock.Mock()
    method = mock.Mock(delivery_tag="delivery-1")
    body = json.dumps(input_message).encode("utf-8")

    worker.handle_message(channel, method, None, body)

    channel.basic_publish.assert_called_once()
    publish_kwargs = channel.basic_publish.call_args.kwargs
    actual_response = json.loads(publish_kwargs["body"].decode("utf-8"))
    expected_response_dict = expected_response.model_dump()

    assert publish_kwargs["routing_key"] == "analysis.response"
    assert actual_response == expected_response_dict
    channel.basic_ack.assert_called_once_with(delivery_tag="delivery-1")
    channel.basic_nack.assert_not_called()


@pytest.mark.test_info(
    title="Проверка обработки некорректного JSON",
    check="Проверяется отклонение повреждённого JSON без повторной постановки в очередь",
    input_data='b"{ invalid json"',
    expected_output="Ответ не публикуется, basic_ack не вызывается, вызывается basic_nack(requeue=False)",
    expected="Worker не публикует ответ, не вызывает basic_ack и вызывает basic_nack с requeue=False",
    actual_success="Повреждённый JSON отклонён через basic_nack с requeue=False, публикация ответа не выполнялась",
)
def test_handle_message_invalid_json_nacks_without_requeue(monkeypatch):
    worker = import_worker(monkeypatch)

    channel = mock.Mock()
    method = mock.Mock(delivery_tag="delivery-2")

    worker.handle_message(channel, method, None, b"{ invalid json")

    channel.basic_nack.assert_called_once_with(delivery_tag="delivery-2", requeue=False)
    channel.basic_ack.assert_not_called()
    channel.basic_publish.assert_not_called()


@pytest.mark.test_info(
    title="Проверка обработки ошибки валидации",
    check="Проверяется отклонение сообщения без обязательного поля values",
    input_data={
        "requestId": "req-1",
        "processId": "proc-1",
        "windowIndex": 0,
        "deviceId": "device-1",
        "sampleRateHz": 100,
        "count": 3,
    },
    expected_output="Ответ не публикуется, basic_ack не вызывается, вызывается basic_nack(requeue=False)",
    expected="Worker не публикует ответ, не вызывает basic_ack и вызывает basic_nack с requeue=False",
    actual_success="Сообщение с ошибкой валидации отклонено через basic_nack с requeue=False, публикация ответа не выполнялась",
)
def test_handle_message_validation_error_nacks_without_requeue(monkeypatch):
    worker = import_worker(monkeypatch)

    channel = mock.Mock()
    method = mock.Mock(delivery_tag="delivery-3")
    body = json.dumps(
        {
            "requestId": "req-1",
            "processId": "proc-1",
            "windowIndex": 0,
            "deviceId": "device-1",
            "sampleRateHz": 100,
            "count": 3,
        }
    ).encode("utf-8")

    worker.handle_message(channel, method, None, body)

    channel.basic_nack.assert_called_once_with(delivery_tag="delivery-3", requeue=False)
    channel.basic_ack.assert_not_called()
    channel.basic_publish.assert_not_called()


@pytest.mark.test_info(
    title="Проверка обработки сообщения обновления паттернов",
    check="Проверяется, что worker перечитывает паттерны из S3 и подтверждает служебное сообщение из patterns.update",
    input_data={"type": "patterns_update"},
    expected_output="reload_patterns вызывается один раз, сообщение подтверждается через basic_ack",
    expected="Worker должен обновить кэш паттернов без перезапуска процесса",
    actual_success="Сообщение patterns.update успешно привело к перезагрузке кэша паттернов",
)
def test_handle_patterns_update_reloads_patterns_and_acks(monkeypatch):
    worker = import_worker(monkeypatch)

    reload_mock = mock.Mock(return_value=[])
    monkeypatch.setattr(worker, "reload_patterns", reload_mock)

    channel = mock.Mock()
    method = mock.Mock(delivery_tag="delivery-4")
    body = json.dumps({"type": "patterns_update"}).encode("utf-8")

    worker.handle_patterns_update(channel, method, None, body)

    reload_mock.assert_called_once_with()
    channel.basic_ack.assert_called_once_with(delivery_tag="delivery-4")
    channel.basic_nack.assert_not_called()


@pytest.mark.test_info(
    title="Проверка отклонения некорректного служебного сообщения",
    check="Проверяется, что неизвестный тип сообщения в patterns.update отклоняется без повторной постановки",
    input_data={"type": "unexpected"},
    expected_output="reload_patterns не вызывается, вызывается basic_nack(requeue=False)",
    expected="Worker не должен принимать неподдерживаемые служебные сообщения",
    actual_success="Некорректное сообщение в patterns.update отклонено",
)
def test_handle_patterns_update_invalid_type_nacks_without_requeue(monkeypatch):
    worker = import_worker(monkeypatch)

    reload_mock = mock.Mock()
    monkeypatch.setattr(worker, "reload_patterns", reload_mock)

    channel = mock.Mock()
    method = mock.Mock(delivery_tag="delivery-5")
    body = json.dumps({"type": "unexpected"}).encode("utf-8")

    worker.handle_patterns_update(channel, method, None, body)

    reload_mock.assert_not_called()
    channel.basic_nack.assert_called_once_with(delivery_tag="delivery-5", requeue=False)
    channel.basic_ack.assert_not_called()


@pytest.mark.test_info(
    title="Проверка переподключения после потери соединения",
    check="Проверяется устойчивость main/run loop при AMQPConnectionError и ожидание перед повторным подключением",
    input_data=[
        "Первый вызов run_worker() выбрасывает AMQPConnectionError",
        "Второй вызов run_worker() выбрасывает KeyboardInterrupt",
        "time.sleep() замокан",
    ],
    expected_output=[
        "run_worker() вызывается два раза",
        "time.sleep() вызывается с RABBIT_RECONNECT_DELAY",
    ],
    expected="После ошибки соединения worker делает паузу RABBIT_RECONNECT_DELAY и повторно вызывает run_worker",
    actual_success="После ошибки соединения выполнена пауза и произведена повторная попытка запуска worker",
)
def test_main_reconnects_after_connection_error(monkeypatch):
    worker = import_worker(monkeypatch)

    run_worker_mock = mock.Mock(
        side_effect=[
            worker.pika.exceptions.AMQPConnectionError("connection lost"),
            KeyboardInterrupt(),
        ]
    )
    sleep_mock = mock.Mock()

    monkeypatch.setattr(worker, "run_worker", run_worker_mock)
    monkeypatch.setattr(worker.time, "sleep", sleep_mock)
    monkeypatch.setattr(worker, "PATTERNS_CACHE", [])

    worker.main()

    assert run_worker_mock.call_count == 2
    sleep_mock.assert_called_once_with(worker.RABBIT_RECONNECT_DELAY)
