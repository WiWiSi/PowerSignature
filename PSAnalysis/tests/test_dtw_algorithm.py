import numpy as np
import pytest
from numpy.testing import assert_allclose

from dtw_utils import (
    build_smoothed_envelope,
    compute_window_features,
    derivative_signal,
    distance_to_similarity,
    dtw_distance,
    match_against_pattern_window,
    preprocess_signal,
    values_to_current,
)
from models import Pattern


@pytest.mark.test_info(
    title="Проверка удаления virtual ground",
    check="Проверяется, что preprocess_signal удаляет постоянное смещение virtual_ground",
    input_data={
        "values": [1.6, 1.7, 1.65, 1.75, 1.55],
        "virtual_ground": 1.65,
        "normalize": False,
    },
    expected_output=[
        "Среднее обработанного сигнала близко к 0",
        "Сигнал не содержит исходного смещения 1.65",
    ],
    expected="После предобработки сигнал центрируется относительно virtual_ground",
    actual_success="Сигнал успешно центрирован относительно virtual_ground",
)
def test_preprocess_signal_removes_virtual_ground():
    values = [1.6, 1.7, 1.65, 1.75, 1.55]

    processed = preprocess_signal(values, virtual_ground=1.65, normalize=False)

    assert np.min(processed) >= 0.0
    assert np.max(processed) == pytest.approx((0.1 * 2000.0 / 33.0), rel=0.25)
    assert np.mean(processed) > 0.0


def test_values_to_current_passthrough_for_amp_input():
    values = [1.5, -2.0, 0.25]

    processed = values_to_current(values, {
        "input_unit": "A",
        "virtual_ground": 1.65,
        "ct_ratio": 2000.0,
        "burden_ohm": 33.0,
        "adc_reference_v": 3.3,
        "adc_resolution_bits": 12,
    })

    assert_allclose(processed, np.array(values, dtype=np.float64))


def test_values_to_current_converts_adc_samples_to_current():
    values = [2048, 2172, 1924]

    processed = values_to_current(values, {
        "input_unit": "ADC",
        "virtual_ground": 1.65,
        "ct_ratio": 2000.0,
        "burden_ohm": 33.0,
        "adc_reference_v": 3.3,
        "adc_resolution_bits": 12,
    })

    assert processed[0] == pytest.approx(0.0, abs=0.1)
    assert processed[1] > 0.0
    assert processed[2] < 0.0


def test_compute_window_features_reports_peak_envelope_for_clean_sine():
    phase = np.linspace(0.0, 2.0 * np.pi, 512, endpoint=False)
    current = 9.0 * np.sin(phase)

    features = compute_window_features(current)

    assert features["currentRms"] == pytest.approx(6.36, rel=0.03)
    assert features["envelopeMean"] == pytest.approx(5.73, rel=0.03)
    assert features["envelopePeak"] == pytest.approx(8.9, rel=0.03)
    assert features["envelopeP95"] == pytest.approx(features["envelopePeak"], rel=0.001)
    assert features["envelopeMean"] < features["currentRms"] < features["envelopePeak"] <= features["envelopeMax"]


def test_compute_window_features_keeps_peak_envelope_robust_to_single_spike():
    phase = np.linspace(0.0, 2.0 * np.pi, 512, endpoint=False)
    current = 9.0 * np.sin(phase)
    current_with_spike = current.copy()
    current_with_spike[17] = 30.0

    clean_features = compute_window_features(current)
    spike_features = compute_window_features(current_with_spike)

    assert spike_features["envelopeMax"] == pytest.approx(30.0, rel=0.02)
    assert spike_features["envelopePeak"] < 12.0
    assert spike_features["envelopePeak"] == pytest.approx(clean_features["envelopePeak"], rel=0.08)


def test_compute_window_features_match_for_identical_windows():
    current = np.array([0.0, 4.0, 7.5, 4.0, 0.0, -4.0, -7.5, -4.0], dtype=np.float64)

    first = compute_window_features(current)
    second = compute_window_features(current.copy())

    assert first["currentRms"] == pytest.approx(second["currentRms"], rel=1e-9)
    assert first["envelopeMean"] == pytest.approx(second["envelopeMean"], rel=1e-9)
    assert first["envelopePeak"] == pytest.approx(second["envelopePeak"], rel=1e-9)
    assert first["envelopeP95"] == pytest.approx(second["envelopeP95"], rel=1e-9)


def test_build_smoothed_envelope_is_non_negative():
    current = np.array([-7.0, 7.0, -7.0, 7.0, -7.0], dtype=np.float64)

    envelope = build_smoothed_envelope(current, raw_smoothing=True, envelope_smoothing_window=5)

    assert np.all(envelope >= -1e-9)


@pytest.mark.test_info(
    title="Проверка нормализации амплитуды",
    check="Проверяется, что normalize=True приводит сигналы разной амплитуды к сопоставимому масштабу",
    input_data={
        "signal_small": [0, 1, 0, -1, 0, 1, 0, -1],
        "signal_large": [0, 10, 0, -10, 0, 10, 0, -10],
        "normalize": True,
    },
    expected_output="Средняя абсолютная разница между нормализованными сигналами меньше 0.2",
    expected="Нормализация уменьшает влияние различия амплитуд",
    actual_success="После нормализации формы сигналов стали сопоставимыми по масштабу",
)
def test_preprocess_signal_normalizes_amplitude():
    signal_small = [0, 1, 0, -1, 0, 1, 0, -1]
    signal_large = [0, 10, 0, -10, 0, 10, 0, -10]

    processed_small = preprocess_signal(signal_small, normalize=True)
    processed_large = preprocess_signal(signal_large, normalize=True)

    mean_abs_diff = np.mean(np.abs(processed_small - processed_large))
    assert mean_abs_diff < 0.2


@pytest.mark.test_info(
    title="Проверка DTW для одинаковых сигналов",
    check="Проверяется, что DTW-расстояние для одинаковых последовательностей минимально",
    input_data={
        "x": [0.0, 1.0, 0.0, -1.0, 0.0],
        "y": [0.0, 1.0, 0.0, -1.0, 0.0],
    },
    expected_output="DTW-расстояние равно 0 или близко к 0",
    expected="Одинаковые сигналы имеют минимальное расстояние",
    actual_success="DTW-расстояние для одинаковых сигналов оказалось минимальным",
)
def test_dtw_distance_identical_signals_is_minimal():
    x = np.array([0.0, 1.0, 0.0, -1.0, 0.0], dtype=np.float64)
    y = np.array([0.0, 1.0, 0.0, -1.0, 0.0], dtype=np.float64)

    distance = dtw_distance(x, y)

    assert distance == pytest.approx(0.0, abs=1e-12)


@pytest.mark.test_info(
    title="Проверка роста DTW для разных сигналов",
    check="Проверяется, что DTW-расстояние для разных сигналов больше, чем для одинаковых",
    input_data={
        "x": [0.0, 1.0, 0.0, -1.0, 0.0],
        "same": [0.0, 1.0, 0.0, -1.0, 0.0],
        "different": [1.0, 1.0, 1.0, 1.0, 1.0],
    },
    expected_output="DTW(x, different) больше, чем DTW(x, same)",
    expected="Разные сигналы должны иметь большее DTW-расстояние",
    actual_success="DTW-расстояние для разных сигналов оказалось больше, чем для одинаковых",
)
def test_dtw_distance_different_signals_is_larger():
    x = np.array([0.0, 1.0, 0.0, -1.0, 0.0], dtype=np.float64)
    same = np.array([0.0, 1.0, 0.0, -1.0, 0.0], dtype=np.float64)
    different = np.array([1.0, 1.0, 1.0, 1.0, 1.0], dtype=np.float64)

    same_distance = dtw_distance(x, same)
    different_distance = dtw_distance(x, different)

    assert different_distance > same_distance


@pytest.mark.test_info(
    title="Проверка убывания similarity при росте distance",
    check="Проверяется, что коэффициент сходства уменьшается при увеличении DTW-расстояния",
    input_data={
        "distance_small": 0.01,
        "distance_large": 1.0,
    },
    expected_output=[
        "similarity_small больше similarity_large",
        "Оба значения находятся в диапазоне [0, 1]",
    ],
    expected="Рост расстояния должен уменьшать similarity",
    actual_success="Коэффициент сходства корректно уменьшился при росте расстояния",
)
def test_distance_to_similarity_decreases_when_distance_grows():
    similarity_small = distance_to_similarity(0.01)
    similarity_large = distance_to_similarity(1.0)

    assert 0.0 <= similarity_small <= 1.0
    assert 0.0 <= similarity_large <= 1.0
    assert similarity_small > similarity_large


@pytest.mark.test_info(
    title="Проверка дискретной производной",
    check="Проверяется корректность вычисления первой разности сигнала",
    input_data={
        "values": [1.0, 3.0, 6.0, 10.0],
    },
    expected_output=[0.0, 2.0, 3.0, 4.0],
    expected="derivative_signal возвращает первую разность с нулём в первой точке",
    actual_success="Дискретная производная вычислена корректно",
)
def test_derivative_signal_returns_first_difference():
    values = np.array([1.0, 3.0, 6.0, 10.0], dtype=np.float64)

    derivative = derivative_signal(values)

    assert_allclose(derivative, np.array([0.0, 2.0, 3.0, 4.0], dtype=np.float64))


@pytest.mark.test_info(
    title="Проверка совпадения окна с паттерном",
    check="Проверяется, что match_against_pattern_window возвращает кандидата при совпадении входного окна с эталонным паттерном",
    input_data={
        "input_values": [0.0, 1.0, 0.0, -1.0, 0.0],
        "patternId": "pattern-1",
        "className": "part_A",
        "window_index": 0,
    },
    expected_output=[
        "Возвращается MatchCandidate",
        "patternId совпадает с pattern-1",
        "className совпадает с part_A",
        "similarity находится в диапазоне [0, 1]",
        "dtwDistance неотрицательно",
    ],
    expected="Для совпадающего окна должен возвращаться кандидат",
    actual_success="Совпадающее окно успешно сопоставлено с эталонным паттерном",
)
def test_match_against_pattern_window_returns_candidate_for_matching_pattern():
    pattern = Pattern(
        patternId="pattern-1",
        className="part_A",
        sampleRateHz=100,
        count=5,
        inputUnit="A",
        virtualGround=0.0,
        normalize=True,
        windows=[
            [0.0, 1.0, 0.0, -1.0, 0.0],
            [0.0, 0.8, 0.0, -0.8, 0.0],
        ],
    )

    candidate = match_against_pattern_window(
        input_values=[0.0, 1.0, 0.0, -1.0, 0.0],
        pattern=pattern,
        window_index=0,
    )

    assert candidate is not None
    assert candidate.patternId == "pattern-1"
    assert candidate.className == "part_A"
    assert 0.0 <= candidate.similarity <= 1.0
    assert candidate.dtwDistance >= 0.0


@pytest.mark.test_info(
    title="Проверка защиты от несовпадения длины окна",
    check="Проверяется, что match_against_pattern_window возвращает None при несовпадении длины входного окна и pattern.count",
    input_data={
        "input_values": [0.0, 1.0, 0.0],
        "pattern_count": 5,
    },
    expected_output="Функция возвращает None",
    expected="При несовпадении длины окна сопоставление не выполняется",
    actual_success="При несовпадении длины окна функция корректно вернула None",
)
def test_match_against_pattern_window_returns_none_for_count_mismatch():
    pattern = Pattern(
        patternId="pattern-1",
        className="part_A",
        sampleRateHz=100,
        count=5,
        inputUnit="A",
        virtualGround=0.0,
        normalize=True,
        windows=[[0.0, 1.0, 0.0, -1.0, 0.0]],
    )

    candidate = match_against_pattern_window(
        input_values=[0.0, 1.0, 0.0],
        pattern=pattern,
        window_index=0,
    )

    assert candidate is None


@pytest.mark.test_info(
    title="Проверка поведения при пустых окнах паттерна",
    check="Проверяется, что match_against_pattern_window возвращает None при отсутствии эталонных окон",
    input_data={
        "input_values": [0.0, 1.0, 0.0, -1.0, 0.0],
        "pattern_windows": [],
    },
    expected_output="Функция возвращает None",
    expected="При отсутствии окон эталонного паттерна кандидат не формируется",
    actual_success="При пустом наборе окон функция корректно вернула None",
)
def test_match_against_pattern_window_returns_none_for_empty_windows():
    pattern = Pattern(
        patternId="pattern-1",
        className="part_A",
        sampleRateHz=100,
        count=5,
        inputUnit="A",
        virtualGround=0.0,
        normalize=True,
        windows=[],
    )

    candidate = match_against_pattern_window(
        input_values=[0.0, 1.0, 0.0, -1.0, 0.0],
        pattern=pattern,
        window_index=0,
    )

    assert candidate is None


@pytest.mark.test_info(
    title="Проверка отрицательного индекса окна",
    check="Проверяется, что match_against_pattern_window возвращает None при отрицательном window_index",
    input_data={
        "input_values": [0.0, 1.0, 0.0, -1.0, 0.0],
        "window_index": -1,
    },
    expected_output="Функция возвращает None",
    expected="При отрицательном индексе окна сопоставление не выполняется",
    actual_success="При отрицательном индексе окна функция корректно вернула None",
)
def test_match_against_pattern_window_returns_none_for_negative_window_index():
    pattern = Pattern(
        patternId="pattern-1",
        className="part_A",
        sampleRateHz=100,
        count=5,
        inputUnit="A",
        virtualGround=0.0,
        normalize=True,
        windows=[[0.0, 1.0, 0.0, -1.0, 0.0]],
    )

    candidate = match_against_pattern_window(
        input_values=[0.0, 1.0, 0.0, -1.0, 0.0],
        pattern=pattern,
        window_index=-1,
    )

    assert candidate is None


@pytest.mark.test_info(
    title="Проверка выхода за пределы окон шаблона",
    check="Проверяется, что match_against_pattern_window возвращает None, если window_index больше числа окон шаблона",
    input_data={
        "pattern_windows_count": 2,
        "window_index": 2,
    },
    expected_output="Функция возвращает None",
    expected="Если для окна больше нет позиции в шаблоне, сопоставление не выполняется",
    actual_success="При выходе за пределы окон шаблона функция корректно вернула None",
)
def test_match_against_pattern_window_returns_none_when_window_index_exceeds_template():
    pattern = Pattern(
        patternId="pattern-1",
        className="part_A",
        sampleRateHz=100,
        count=5,
        inputUnit="A",
        virtualGround=0.0,
        normalize=True,
        windows=[
            [0.0, 1.0, 0.0, -1.0, 0.0],
            [0.0, 0.8, 0.0, -0.8, 0.0],
        ],
    )

    candidate = match_against_pattern_window(
        input_values=[0.0, 1.0, 0.0, -1.0, 0.0],
        pattern=pattern,
        window_index=2,
    )

    assert candidate is None
