import importlib
import json
import sys
import types
from unittest import mock

import pytest

from models import MatchCandidate, MatchRequest, Pattern


def import_worker(monkeypatch):
    sys.modules.pop("worker", None)

    fake_pattern_loader = types.ModuleType("pattern_loader")
    fake_pattern_loader.load_patterns = mock.Mock(return_value=[])
    monkeypatch.setitem(sys.modules, "pattern_loader", fake_pattern_loader)

    return importlib.import_module("worker")


def make_request(
    request_id="req-known-1",
    process_id="proc-known-1",
    window_index=0,
    sample_rate_hz=100,
    count=3,
    values=None,
):
    if values is None:
        values = [1.0, 1.1, 0.9]

    return MatchRequest(
        requestId=request_id,
        processId=process_id,
        windowIndex=window_index,
        deviceId="device-1",
        sampleRateHz=sample_rate_hz,
        count=count,
        values=values,
    )


def make_pattern(pattern_id, class_name, sample_rate_hz=100, count=3):
    return Pattern(
        patternId=pattern_id,
        className=class_name,
        sampleRateHz=sample_rate_hz,
        count=count,
        virtualGround=0.0,
        normalize=True,
        windows=[[0.0] * count],
    )


@pytest.mark.test_info(
    title="Проверка unknown-ответа при отсутствии кандидатов",
    check="Проверяется, что build_match_response формирует корректный unknown-ответ, если подходящие кандидаты отсутствуют",
    input_data={
        "requestId": "req-unknown-1",
        "processId": "proc-unknown-1",
        "windowIndex": 0,
        "deviceId": "device-1",
        "sampleRateHz": 100,
        "count": 3,
        "values": [1.0, 1.1, 0.9],
        "patterns": [],
    },
    expected_output={
        "predictedClass": "unknown",
        "isUnknown": True,
        "similarity": 0.0,
        "dtwDistance": 999999.0,
        "bestPatternId": None,
        "bestSimilarityGap": 0.0,
        "matchedPatternsCount": 0,
        "candidates": [],
        "method": "dtw-robust",
    },
    expected="При отсутствии кандидатов сервис должен вернуть unknown-результат",
    actual_success="При отсутствии кандидатов сформирован корректный unknown-ответ",
)
def test_build_match_response_returns_unknown_when_no_candidates(monkeypatch):
    worker = import_worker(monkeypatch)
    monkeypatch.setattr(worker, "PATTERNS_CACHE", [])

    request = make_request(
        request_id="req-unknown-1",
        process_id="proc-unknown-1",
    )

    response = worker.build_match_response(request)

    assert response.predictedClass == "unknown"
    assert response.isUnknown is True
    assert response.similarity == 0.0
    assert response.dtwDistance == 999999.0
    assert response.bestPatternId is None
    assert response.bestSimilarityGap == 0.0
    assert response.matchedPatternsCount == 0
    assert response.candidates == []
    assert response.method == "dtw-current-envelope"


@pytest.mark.test_info(
    title="Проверка уверенного распознавания",
    check="Проверяется формирование результата при высоком сходстве и достаточном отрыве лучшего кандидата",
    input_data={
        "request": {
            "requestId": "req-known-1",
            "processId": "proc-known-1",
            "windowIndex": 0,
            "sampleRateHz": 100,
            "count": 3,
            "values": [1.0, 1.1, 0.9],
        },
        "candidates": [
            {"patternId": "pattern-1", "className": "part_A", "similarity": 0.92, "dtwDistance": 0.01},
            {"patternId": "pattern-2", "className": "part_B", "similarity": 0.70, "dtwDistance": 0.20},
        ],
    },
    expected_output={
        "predictedClass": "part_A",
        "isUnknown": False,
        "bestPatternId": "pattern-1",
        "bestSimilarityGap": 0.22,
    },
    expected="Сервис формирует результат с распознанным классом part_A",
    actual_success="Результат анализа сформирован с распознанным классом part_A",
)
def test_build_match_response_returns_known_class_for_confident_match(monkeypatch):
    worker = import_worker(monkeypatch)

    patterns = [
        make_pattern("pattern-1", "part_A"),
        make_pattern("pattern-2", "part_B"),
    ]
    monkeypatch.setattr(worker, "PATTERNS_CACHE", patterns)
    monkeypatch.setattr(
        worker,
        "match_against_pattern_window",
        mock.Mock(
            side_effect=[
                MatchCandidate(
                    patternId="pattern-1",
                    className="part_A",
                    dtwDistance=0.01,
                    similarity=0.92,
                ),
                MatchCandidate(
                    patternId="pattern-2",
                    className="part_B",
                    dtwDistance=0.20,
                    similarity=0.70,
                ),
            ]
        ),
    )

    response = worker.build_match_response(make_request())

    assert response.predictedClass == "part_A"
    assert response.isUnknown is False
    assert response.bestPatternId == "pattern-1"
    assert response.similarity == 0.92
    assert response.dtwDistance == 0.01
    assert response.bestSimilarityGap == pytest.approx(0.22)
    assert response.matchedPatternsCount == 2
    assert response.method == "dtw-current-envelope"
    assert len(response.candidates) == 2
    assert response.candidates[0].patternId == "pattern-1"


@pytest.mark.test_info(
    title="Проверка unknown при низком сходстве",
    check="Проверяется, что build_match_response возвращает unknown-результат при слишком низком similarity",
    input_data={
        "candidate": {
            "patternId": "pattern-low",
            "className": "part_low",
            "dtwDistance": 0.8,
            "similarity": 0.20,
        }
    },
    expected_output={
        "predictedClass": "unknown",
        "isUnknown": True,
        "bestPatternId": None,
        "similarity": 0.20,
        "dtwDistance": 0.8,
        "matchedPatternsCount": 1,
    },
    expected="При низком сходстве результат должен быть помечен как unknown",
    actual_success="Низкое сходство корректно привело к unknown-результату",
)
def test_build_match_response_returns_unknown_for_low_similarity(monkeypatch):
    worker = import_worker(monkeypatch)

    monkeypatch.setattr(worker, "PATTERNS_CACHE", [make_pattern("pattern-low", "part_low")])
    monkeypatch.setattr(
        worker,
        "match_against_pattern_window",
        mock.Mock(
            return_value=MatchCandidate(
                patternId="pattern-low",
                className="part_low",
                dtwDistance=0.8,
                similarity=0.20,
            )
        ),
    )

    response = worker.build_match_response(make_request())

    assert response.predictedClass == "unknown"
    assert response.isUnknown is True
    assert response.bestPatternId is None
    assert response.similarity == 0.20
    assert response.dtwDistance == 0.8
    assert response.matchedPatternsCount == 1


@pytest.mark.test_info(
    title="Проверка unknown при малом отрыве лидера",
    check="Проверяется, что близкие по similarity лучшие кандидаты приводят к unknown-результату",
    input_data={
        "candidate_1": {"patternId": "pattern-1", "className": "part_A", "similarity": 0.90, "dtwDistance": 0.01},
        "candidate_2": {"patternId": "pattern-2", "className": "part_B", "similarity": 0.86, "dtwDistance": 0.02},
    },
    expected_output={
        "predictedClass": "unknown",
        "isUnknown": True,
        "bestPatternId": None,
        "bestSimilarityGap": 0.04,
    },
    expected="Если разрыв между лучшими кандидатами меньше GAP_THRESHOLD, результат должен быть unknown",
    actual_success="Малый разрыв между лидерами корректно привёл к unknown-результату",
)
def test_build_match_response_returns_unknown_when_similarity_gap_is_small(monkeypatch):
    worker = import_worker(monkeypatch)

    monkeypatch.setattr(
        worker,
        "PATTERNS_CACHE",
        [
            make_pattern("pattern-1", "part_A"),
            make_pattern("pattern-2", "part_B"),
        ],
    )
    monkeypatch.setattr(
        worker,
        "match_against_pattern_window",
        mock.Mock(
            side_effect=[
                MatchCandidate(
                    patternId="pattern-1",
                    className="part_A",
                    dtwDistance=0.01,
                    similarity=0.90,
                ),
                MatchCandidate(
                    patternId="pattern-2",
                    className="part_B",
                    dtwDistance=0.02,
                    similarity=0.86,
                ),
            ]
        ),
    )

    response = worker.build_match_response(make_request())

    assert response.predictedClass == "unknown"
    assert response.isUnknown is True
    assert response.bestPatternId is None
    assert response.bestSimilarityGap == pytest.approx(0.04)
    assert response.candidates[0].patternId == "pattern-1"
    assert response.candidates[1].patternId == "pattern-2"


@pytest.mark.test_info(
    title="Проверка rescue-логики для пограничного совпадения",
    check="Проверяется, что пограничное similarity может быть признано known при большом отрыве от второго кандидата",
    input_data={
        "candidate_1": {"patternId": "pattern-1", "className": "part_A", "similarity": 0.45, "dtwDistance": 0.10},
        "candidate_2": {"patternId": "pattern-2", "className": "part_B", "similarity": 0.10, "dtwDistance": 0.50},
    },
    expected_output={
        "predictedClass": "part_A",
        "isUnknown": False,
        "bestPatternId": "pattern-1",
        "bestSimilarityGap": 0.35,
        "similarity": 0.45,
    },
    expected="Пограничное совпадение должно быть сохранено как known при сильном отрыве лидера",
    actual_success="Rescue-логика корректно сохранила пограничное совпадение как known",
)
def test_build_match_response_rescues_borderline_match_with_strong_gap(monkeypatch):
    worker = import_worker(monkeypatch)

    monkeypatch.setattr(
        worker,
        "PATTERNS_CACHE",
        [
            make_pattern("pattern-1", "part_A"),
            make_pattern("pattern-2", "part_B"),
        ],
    )
    monkeypatch.setattr(
        worker,
        "match_against_pattern_window",
        mock.Mock(
            side_effect=[
                MatchCandidate(
                    patternId="pattern-1",
                    className="part_A",
                    dtwDistance=0.10,
                    similarity=0.45,
                ),
                MatchCandidate(
                    patternId="pattern-2",
                    className="part_B",
                    dtwDistance=0.50,
                    similarity=0.10,
                ),
            ]
        ),
    )

    response = worker.build_match_response(make_request())

    assert response.predictedClass == "part_A"
    assert response.isUnknown is False
    assert response.bestPatternId == "pattern-1"
    assert response.bestSimilarityGap == pytest.approx(0.35)
    assert response.similarity == 0.45


@pytest.mark.test_info(
    title="Проверка ограничения списка кандидатов по TOP_K",
    check="Проверяется, что в итоговый MatchResponse попадают только TOP_K лучших кандидатов",
    input_data={
        "candidates_count": 5,
        "top_distances": [0.01, 0.02, 0.03],
    },
    expected_output="В ответе остаются только TOP_K лучших кандидатов, отсортированных по dtwDistance",
    expected="Список кандидатов должен быть ограничен до TOP_K",
    actual_success="Список кандидатов корректно ограничен до TOP_K лучших совпадений",
)
def test_build_match_response_limits_candidates_to_top_k(monkeypatch):
    worker = import_worker(monkeypatch)

    patterns = [
        make_pattern("pattern-1", "part_A"),
        make_pattern("pattern-2", "part_B"),
        make_pattern("pattern-3", "part_C"),
        make_pattern("pattern-4", "part_D"),
        make_pattern("pattern-5", "part_E"),
    ]
    monkeypatch.setattr(worker, "PATTERNS_CACHE", patterns)
    monkeypatch.setattr(
            worker,
            "match_against_pattern_window",
            mock.Mock(
                side_effect=[
                    MatchCandidate(patternId="pattern-1", className="part_A", dtwDistance=0.01, similarity=0.95),
                    MatchCandidate(patternId="pattern-2", className="part_B", dtwDistance=0.02, similarity=0.90),
                    MatchCandidate(patternId="pattern-3", className="part_C", dtwDistance=0.03, similarity=0.85),
                    MatchCandidate(patternId="pattern-4", className="part_D", dtwDistance=0.04, similarity=0.80),
                    MatchCandidate(patternId="pattern-5", className="part_E", dtwDistance=0.05, similarity=0.75),
                ]
            ),
        )

    response = worker.build_match_response(make_request())

    assert len(response.candidates) == worker.TOP_K
    assert [candidate.patternId for candidate in response.candidates] == [
        "pattern-1",
        "pattern-2",
        "pattern-3",
    ]
    assert [candidate.dtwDistance for candidate in response.candidates] == [0.01, 0.02, 0.03]


@pytest.mark.test_info(
    title="Проверка фильтрации паттернов по sampleRateHz и count",
    check="Проверяется, что build_match_response анализирует только паттерны с подходящими sampleRateHz и count",
    input_data={
        "request": {"sampleRateHz": 100, "count": 3},
        "patterns": [
            {"patternId": "pattern-ok", "sampleRateHz": 100, "count": 3},
            {"patternId": "pattern-wrong-rate", "sampleRateHz": 200, "count": 3},
            {"patternId": "pattern-wrong-count", "sampleRateHz": 100, "count": 5},
        ],
    },
    expected_output="match_against_pattern_window вызывается только для подходящего паттерна",
    expected="Неподходящие по частоте и count паттерны не участвуют в анализе",
    actual_success="Фильтрация паттернов по sampleRateHz и count сработала корректно",
)
def test_build_match_response_skips_patterns_with_wrong_sample_rate_or_count(monkeypatch):
    worker = import_worker(monkeypatch)

    pattern_ok = make_pattern("pattern-ok", "part_A", sample_rate_hz=100, count=3)
    pattern_wrong_rate = make_pattern("pattern-wrong-rate", "part_B", sample_rate_hz=200, count=3)
    pattern_wrong_count = make_pattern("pattern-wrong-count", "part_C", sample_rate_hz=100, count=5)
    monkeypatch.setattr(
        worker,
        "PATTERNS_CACHE",
        [pattern_ok, pattern_wrong_rate, pattern_wrong_count],
    )

    match_mock = mock.Mock(
        return_value=MatchCandidate(
            patternId="pattern-ok",
            className="part_A",
            dtwDistance=0.01,
            similarity=0.95,
        )
    )
    monkeypatch.setattr(worker, "match_against_pattern_window", match_mock)

    response = worker.build_match_response(make_request())

    match_mock.assert_called_once()
    assert match_mock.call_args.kwargs["pattern"].patternId == "pattern-ok"
    assert response.matchedPatternsCount == 1


@pytest.mark.test_info(
    title="Проверка unknown-ответа для окна вне шаблона",
    check="Проверяется, что build_match_response возвращает unknown для конкретного окна, если ни один паттерн не содержит такого windowIndex",
    input_data={
        "request": {"windowIndex": 5},
        "pattern_windows_count": 2,
    },
    expected_output={
        "predictedClass": "unknown",
        "isUnknown": True,
        "matchedPatternsCount": 0,
    },
    expected="Если окно выходит за границы всех шаблонов, ответ для этого окна должен быть unknown",
    actual_success="Для окна вне диапазона шаблона сформирован per-window unknown-ответ",
)
def test_build_match_response_returns_unknown_when_window_index_exceeds_all_patterns(monkeypatch):
    worker = import_worker(monkeypatch)

    monkeypatch.setattr(
        worker,
        "PATTERNS_CACHE",
        [
            Pattern(
                patternId="pattern-1",
                className="part_A",
                sampleRateHz=100,
                count=3,
                virtualGround=0.0,
                normalize=True,
                windows=[
                    [1.0, 1.1, 0.9],
                    [0.9, 1.0, 1.1],
                ],
            )
        ],
    )

    response = worker.build_match_response(make_request(window_index=5))

    assert response.predictedClass == "unknown"
    assert response.isUnknown is True
    assert response.bestPatternId is None
    assert response.matchedPatternsCount == 0


@pytest.mark.test_info(
    title="Проверка JSON-сериализации MatchResponse",
    check="Проверяется, что результат анализа корректно сериализуется в JSON для передачи backend-у",
    input_data={
        "response_source": "уверенное распознавание",
    },
    expected_output=[
        "JSON содержит обязательные поля MatchResponse",
        "predictedClass равно part_A",
        "isUnknown равно False",
    ],
    expected="MatchResponse должен сериализоваться в валидный JSON со всеми обязательными полями",
    actual_success="MatchResponse успешно сериализован в JSON с обязательными полями",
)
def test_match_response_serializes_to_json_with_required_fields(monkeypatch):
    worker = import_worker(monkeypatch)

    monkeypatch.setattr(
        worker,
        "PATTERNS_CACHE",
        [
            make_pattern("pattern-1", "part_A"),
            make_pattern("pattern-2", "part_B"),
        ],
    )
    monkeypatch.setattr(
        worker,
        "match_against_pattern_window",
        mock.Mock(
            side_effect=[
                MatchCandidate(
                    patternId="pattern-1",
                    className="part_A",
                    dtwDistance=0.01,
                    similarity=0.92,
                ),
                MatchCandidate(
                    patternId="pattern-2",
                    className="part_B",
                    dtwDistance=0.20,
                    similarity=0.70,
                ),
            ]
        ),
    )

    response = worker.build_match_response(make_request())
    payload = json.loads(response.model_dump_json())

    required_fields = {
        "requestId",
        "processId",
        "windowIndex",
        "predictedClass",
        "isUnknown",
        "similarity",
        "dtwDistance",
        "bestPatternId",
        "bestSimilarityGap",
        "matchedPatternsCount",
        "method",
        "candidates",
    }

    assert required_fields.issubset(payload.keys())
    assert payload["predictedClass"] == "part_A"
    assert payload["isUnknown"] is False


@pytest.mark.test_info(
    title="Проверка атомарного применения нового кэша паттернов",
    check="Проверяется, что текущий цикл анализа использует снимок кэша, а обновлённый паттерн применяется только к следующему сообщению",
    input_data={
        "initial_patterns": ["pattern-old"],
        "reloaded_patterns": ["pattern-new"],
    },
    expected_output="Первый ответ строится по старому паттерну, второй после reload_patterns строится по новому",
    expected="Обновление кэша не должно менять паттерны посреди уже начатой обработки сообщения",
    actual_success="Новый паттерн начал применяться только со следующего цикла обработки",
)
def test_reloaded_patterns_are_used_only_for_next_messages(monkeypatch):
    worker = import_worker(monkeypatch)

    old_pattern = make_pattern("pattern-old", "part_old")
    new_pattern = make_pattern("pattern-new", "part_new")
    monkeypatch.setattr(worker, "PATTERNS_CACHE", [old_pattern])

    seen_pattern_ids = []

    def match_side_effect(*, pattern, **kwargs):
        seen_pattern_ids.append(pattern.patternId)
        return MatchCandidate(
            patternId=pattern.patternId,
            className=pattern.className,
            dtwDistance=0.01,
            similarity=0.95,
        )

    monkeypatch.setattr(worker, "match_against_pattern_window", mock.Mock(side_effect=match_side_effect))
    monkeypatch.setattr(worker, "load_patterns", mock.Mock(return_value=[new_pattern]))

    first_response = worker.build_match_response(make_request(request_id="req-old"))
    worker.reload_patterns()
    second_response = worker.build_match_response(make_request(request_id="req-new"))

    assert first_response.bestPatternId == "pattern-old"
    assert second_response.bestPatternId == "pattern-new"
    assert seen_pattern_ids == ["pattern-old", "pattern-new"]
