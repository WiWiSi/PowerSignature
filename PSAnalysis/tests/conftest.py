import json
from datetime import datetime
from pathlib import Path

import pytest


REPORT_TITLE = "# Отчёт о тестировании жизненного цикла сервиса анализа"
REPORT_PATH = Path("test-results") / "worker_lifecycle_report.md"


def _escape_cell(value):
    text = str(value)
    text = text.replace("|", "\\|")
    text = text.replace("\r\n", " ")
    text = text.replace("\n", " ")
    return " ".join(text.split())


def _build_table_lines(results):
    lines = [
        "| № | Тип теста | Тест | Проверяемый сценарий | Ожидаемый результат | Фактический результат | Статус |",
        "|---|---|---|---|---|---|---|",
    ]

    for index, result in enumerate(results, start=1):
        lines.append(
            "| {index} | {kind} | {title} | {check} | {expected} | {actual} | {status} |".format(
                index=index,
                kind=_escape_cell(result["kind"]),
                title=_escape_cell(result["title"]),
                check=_escape_cell(result["check"]),
                expected=_escape_cell(result["expected"]),
                actual=_escape_cell(result["actual"]),
                status=_escape_cell(result["status"]),
            )
        )

    return lines


def _format_block(value):
    if value is None:
        return "  Не указано"

    if isinstance(value, list):
        if value and all(isinstance(item, str) for item in value):
            return "\n".join(f"  {item}" for item in value)
        return json.dumps(value, ensure_ascii=False, indent=2)

    if isinstance(value, dict):
        return json.dumps(value, ensure_ascii=False, indent=2)

    if isinstance(value, str):
        return f"  {value}"

    return f"  {value}"


def _status_from_report(report):
    if report.passed:
        return "ПРОЙДЕН"
    if report.skipped:
        return "ПРОПУЩЕН"
    return "НЕ ПРОЙДЕН"


def _test_kind(item):
    if "test_match_response_building.py" in item.nodeid:
        return "result"
    if "test_dtw_algorithm.py" in item.nodeid:
        return "algorithm"
    if item.get_closest_marker("integration") is not None:
        return "integration"
    return "unit"


def pytest_configure(config):
    config._worker_lifecycle_results = []
    config.addinivalue_line(
        "markers",
        "integration: интеграционные тесты с реальными внешними сервисами",
    )
    config.addinivalue_line(
        "markers",
        "test_info(title, check, expected, actual_success, input_data, expected_output): описание теста для отчёта ВКР",
    )


@pytest.hookimpl(hookwrapper=True)
def pytest_runtest_makereport(item, call):
    outcome = yield
    report = outcome.get_result()

    if report.when != "call":
        return

    marker = item.get_closest_marker("test_info")
    if marker is None:
        return

    status = _status_from_report(report)
    actual = marker.kwargs.get("actual_success", "Тест выполнен успешно")

    if report.failed:
        actual = str(report.longrepr)
    elif report.skipped:
        actual = "Тест пропущен"

    item.config._worker_lifecycle_results.append(
        {
            "nodeid": item.nodeid,
            "kind": _test_kind(item),
            "title": marker.kwargs.get("title", item.name),
            "check": marker.kwargs.get("check", "Описание не указано"),
            "expected": marker.kwargs.get("expected", "Ожидаемый результат не указан"),
            "actual": actual,
            "status": status,
            "input_data": marker.kwargs.get("input_data"),
            "expected_output": marker.kwargs.get("expected_output"),
        }
    )


def pytest_sessionfinish(session, exitstatus):
    results = session.config._worker_lifecycle_results
    report_time = datetime.now().strftime("%d.%m.%Y %H:%M:%S")
    passed_count = sum(result["status"] == "ПРОЙДЕН" for result in results)
    failed_count = sum(result["status"] == "НЕ ПРОЙДЕН" for result in results)
    unit_count = sum(result["kind"] == "unit" for result in results)
    result_count = sum(result["kind"] == "result" for result in results)
    algorithm_count = sum(result["kind"] == "algorithm" for result in results)
    integration_count = sum(result["kind"] == "integration" for result in results)

    REPORT_PATH.parent.mkdir(parents=True, exist_ok=True)

    report_lines = [
        REPORT_TITLE,
        "",
        f"Дата запуска: {report_time}",
        f"Всего тестов: {len(results)}",
        f"Unit-тестов: {unit_count}",
        f"Тестов формирования результата: {result_count}",
        f"Алгоритмических тестов: {algorithm_count}",
        f"Integration-тестов: {integration_count}",
        f"Пройдено: {passed_count}",
        f"Не пройдено: {failed_count}",
        "",
        "Unit-тесты проверяют изолированную логику worker-сервиса с использованием mock-объектов.",
        "Тесты формирования результата проверяют построение MatchResponse, unknown-логику и JSON-сериализацию ответа.",
        "Алгоритмические тесты проверяют предобработку сигнала, DTW-метрики и сопоставление с эталонными окнами.",
        "Integration-тесты проверяют реальный обмен сообщениями через RabbitMQ.",
        "",
    ]
    report_lines.extend(_build_table_lines(results))
    report_lines.append("")

    REPORT_PATH.write_text("\n".join(report_lines), encoding="utf-8-sig")


def pytest_terminal_summary(terminalreporter, exitstatus, config):
    results = config._worker_lifecycle_results

    for result in results:
        terminalreporter.write_line("-" * 60)
        terminalreporter.write_line(
            f"[{result['status']}] {result['title']} ({result['kind']})"
        )
        terminalreporter.write_line("-" * 60)
        terminalreporter.write_line("Проверяется:")
        terminalreporter.write_line(f"  {result['check']}")
        terminalreporter.write_line("")
        terminalreporter.write_line("Входные данные:")
        terminalreporter.write_line(_format_block(result["input_data"]))
        terminalreporter.write_line("")
        terminalreporter.write_line("Ожидаемый результат:")
        terminalreporter.write_line(_format_block(result["expected_output"]))
        terminalreporter.write_line("")
        terminalreporter.write_line("Фактический результат:")
        terminalreporter.write_line(_format_block(result["actual"]))
        terminalreporter.write_line("")
        terminalreporter.write_line(f"Статус: {result['status']}")
        terminalreporter.write_line("")
