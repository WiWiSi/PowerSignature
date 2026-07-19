import math
from typing import List, Optional

import numpy as np

import config
from models import MatchCandidate, Pattern


def values_to_voltage(
    values: list[float] | np.ndarray,
    input_unit: str,
    adc_reference_v: float,
    adc_resolution_bits: int,
) -> np.ndarray:
    arr = np.asarray(values, dtype=np.float64)
    normalized_unit = (input_unit or "V").strip().upper()

    if normalized_unit == "ADC":
        return arr / ((2 ** adc_resolution_bits) - 1) * adc_reference_v

    return arr


def voltage_to_current(
    values: list[float] | np.ndarray,
    virtual_ground_v: float,
    ct_ratio: float = 2000.0,
    burden_ohm: float = 33.0,
) -> np.ndarray:
    arr = np.asarray(values, dtype=np.float64)
    if abs(burden_ohm) < 1e-12:
        raise ValueError("burden_ohm must be non-zero")
    return (arr - virtual_ground_v) * (ct_ratio / burden_ohm)


def detect_likely_input_unit(values: list[float] | np.ndarray) -> str:
    arr = np.asarray(values, dtype=np.float64)
    if arr.size == 0:
        return "UNKNOWN"
    min_value = float(np.min(arr))
    max_value = float(np.max(arr))
    if min_value >= 0.0 and max_value > 100.0:
        return "ADC"
    if min_value >= 0.0 and max_value <= 5.0:
        return "V"
    return "A"


def values_to_current(values: list[float] | np.ndarray, processing: dict) -> np.ndarray:
    input_unit = (processing.get("input_unit") or "V").strip().upper()
    arr = np.asarray(values, dtype=np.float64)

    if input_unit in {"A", "AMP", "AMPS"}:
        return arr

    if input_unit == "ADC":
        voltage = values_to_voltage(
            arr,
            input_unit=input_unit,
            adc_reference_v=processing["adc_reference_v"],
            adc_resolution_bits=processing["adc_resolution_bits"],
        )
        return voltage_to_current(
            voltage,
            virtual_ground_v=processing["virtual_ground"],
            ct_ratio=processing["ct_ratio"],
            burden_ohm=processing["burden_ohm"],
        )

    return voltage_to_current(
        arr,
        virtual_ground_v=processing["virtual_ground"],
        ct_ratio=processing["ct_ratio"],
        burden_ohm=processing["burden_ohm"],
    )


def build_rectified_current(current: np.ndarray) -> np.ndarray:
    return np.abs(np.asarray(current, dtype=np.float64))


def smooth_with_edge_padding(values: np.ndarray, kernel: np.ndarray) -> np.ndarray:
    values = np.asarray(values, dtype=np.float64)
    kernel = np.asarray(kernel, dtype=np.float64)
    if values.size == 0 or kernel.size == 0:
        return values.copy()
    pad_width = kernel.size // 2
    padded = np.pad(values, pad_width, mode="edge")
    return np.convolve(padded, kernel, mode="valid")


def build_smoothed_envelope(
    current: np.ndarray,
    raw_smoothing: bool = True,
    envelope_smoothing_window: int = 5,
) -> np.ndarray:
    current = np.asarray(current, dtype=np.float64)

    if raw_smoothing and current.size >= 3:
        kernel = np.array([0.25, 0.5, 0.25], dtype=np.float64)
        current = smooth_with_edge_padding(current, kernel)

    envelope = build_rectified_current(current)

    if envelope_smoothing_window >= 3 and envelope.size >= envelope_smoothing_window:
        kernel = np.ones(envelope_smoothing_window, dtype=np.float64) / envelope_smoothing_window
        envelope = smooth_with_edge_padding(envelope, kernel)

    if np.any(envelope < -1e-9):
        raise ValueError("Current envelope must be non-negative before normalization")

    return envelope


def build_current_envelope(
    current: np.ndarray,
    raw_smoothing: bool = True,
    envelope_smoothing_window: int = 5,
) -> np.ndarray:
    return build_smoothed_envelope(current, raw_smoothing, envelope_smoothing_window)


def _compute_peak_statistics(rectified: np.ndarray) -> dict:
    rectified = np.asarray(rectified, dtype=np.float64)
    if rectified.size == 0:
        return {
            "envelopeMean": 0.0,
            "envelopePeak": 0.0,
            "envelopeMax": 0.0,
            "envelopeP95": 0.0,
        }

    clipped = rectified
    if config.SIGNATURE_PEAK_USE_DYNAMIC_CLIP:
        median = float(np.median(rectified))
        mad = float(np.median(np.abs(rectified - median)))
        robust_std = 1.4826 * mad
        if robust_std > 1e-12:
            upper_limit = median + config.SIGNATURE_PEAK_CLIP_MAD_K * robust_std
            clipped = np.minimum(rectified, upper_limit)

    envelope_mean = float(np.mean(rectified))
    envelope_max = float(np.max(rectified))
    if not config.SIGNATURE_PEAK_ENVELOPE_ENABLED:
        return {
            "envelopeMean": envelope_mean,
            "envelopePeak": envelope_mean,
            "envelopeMax": envelope_max,
            "envelopeP95": envelope_mean,
        }

    peak_method = str(config.SIGNATURE_PEAK_ENVELOPE_METHOD or "PERCENTILE").strip().upper()
    percentile = min(max(config.SIGNATURE_PEAK_ENVELOPE_PERCENTILE, 0.0), 100.0)
    envelope_p95 = float(np.percentile(clipped, percentile))
    envelope_peak = envelope_max if peak_method == "MAX" else envelope_p95
    return {
        "envelopeMean": envelope_mean,
        "envelopePeak": envelope_peak,
        "envelopeMax": envelope_max,
        "envelopeP95": envelope_p95,
    }


def smooth_trend_values(values: List[float], smoothing_window: int) -> np.ndarray:
    arr = np.asarray(values, dtype=np.float64)
    if arr.size == 0 or smoothing_window < 2 or arr.size < smoothing_window:
        return arr.copy()

    kernel = np.ones(smoothing_window, dtype=np.float64) / smoothing_window
    return smooth_with_edge_padding(arr, kernel)


def normalize_signal(values: np.ndarray) -> np.ndarray:
    arr = np.asarray(values, dtype=np.float64)
    if arr.size == 0:
        return arr

    median = np.median(arr)
    mad = np.median(np.abs(arr - median))
    robust_std = 1.4826 * mad
    arr = arr - median

    if robust_std > 1e-12:
        arr = arr / robust_std
    else:
        std = np.std(arr)
        if std > 1e-12:
            arr = arr / std
        else:
            arr = np.zeros_like(arr)

    return np.clip(arr, -4.0, 4.0)


def compute_window_features(current: np.ndarray) -> dict:
    current = np.asarray(current, dtype=np.float64)
    rectified = build_rectified_current(current)
    current_rms = float(np.sqrt(np.mean(current ** 2))) if current.size else 0.0
    peak_stats = _compute_peak_statistics(rectified)
    return {
        "currentRms": current_rms,
        "envelopeMean": peak_stats["envelopeMean"],
        "envelopePeak": peak_stats["envelopePeak"],
        "envelopeMax": peak_stats["envelopeMax"],
        "envelopeP95": peak_stats["envelopeP95"],
    }


def compute_current_features(current: np.ndarray, envelope: np.ndarray) -> dict:
    _ = envelope
    return compute_window_features(current)


def build_load_feature_vector(current: np.ndarray) -> np.ndarray:
    features = compute_window_features(current)
    return np.asarray(
        [features["currentRms"], features["envelopePeak"], features["envelopeMean"]],
        dtype=np.float64,
    )


def preprocess_signal(
    values: List[float],
    virtual_ground: float = 0.0,
    normalize: bool = True
) -> np.ndarray:
    processing = {
        "input_unit": config.SIGNATURE_INPUT_UNIT,
        "virtual_ground": virtual_ground,
        "ct_ratio": config.SIGNATURE_CT_RATIO,
        "burden_ohm": config.SIGNATURE_BURDEN_OHM,
        "adc_reference_v": config.SIGNATURE_ADC_REFERENCE_V,
        "adc_resolution_bits": config.SIGNATURE_ADC_RESOLUTION_BITS,
    }
    current = values_to_current(values, processing)
    envelope = build_current_envelope(
        current,
        raw_smoothing=config.SIGNATURE_RAW_SMOOTHING_ENABLED,
        envelope_smoothing_window=config.SIGNATURE_ENVELOPE_SMOOTHING_WINDOW,
    )
    return normalize_signal(envelope) if normalize else envelope


def huber_cost(delta: float, threshold: float = 1.5) -> float:
    abs_delta = abs(delta)
    if abs_delta <= threshold:
        return 0.5 * abs_delta * abs_delta
    return threshold * (abs_delta - 0.5 * threshold)


def dtw_distance(
    x: np.ndarray,
    y: np.ndarray,
    window_ratio: float = 0.15
) -> float:
    n = len(x)
    m = len(y)

    dtw = np.full((n + 1, m + 1), np.inf, dtype=np.float64)
    dtw[0, 0] = 0.0

    radius = max(1, int(max(n, m) * window_ratio))

    for i in range(1, n + 1):
        j_start = max(1, i - radius)
        j_end = min(m, i + radius)
        for j in range(j_start, j_end + 1):
            cost = huber_cost(x[i - 1] - y[j - 1])
            dtw[i, j] = cost + min(
                dtw[i - 1, j],
                dtw[i, j - 1],
                dtw[i - 1, j - 1]
            )

    return float(dtw[n, m] / (n + m))


def distance_to_similarity(distance: float, alpha: float = 8.0) -> float:
    similarity = math.exp(-alpha * distance)
    return max(0.0, min(1.0, similarity))


def derivative_signal(values: np.ndarray) -> np.ndarray:
    if values.size < 2:
        return np.zeros_like(values)
    return np.diff(values, prepend=values[0])


def _resolve_pattern_processing(pattern: Pattern) -> dict:
    return {
        "input_unit": getattr(pattern, "inputUnit", config.SIGNATURE_INPUT_UNIT),
        "unit": getattr(pattern, "unit", config.SIGNATURE_UNIT),
        "virtual_ground": getattr(pattern, "virtualGround", config.SIGNATURE_VIRTUAL_GROUND_V),
        "ct_ratio": getattr(pattern, "ctRatio", config.SIGNATURE_CT_RATIO),
        "burden_ohm": getattr(pattern, "burdenOhm", config.SIGNATURE_BURDEN_OHM),
        "adc_reference_v": getattr(pattern, "adcReferenceV", config.SIGNATURE_ADC_REFERENCE_V),
        "adc_resolution_bits": getattr(pattern, "adcResolutionBits", config.SIGNATURE_ADC_RESOLUTION_BITS),
    }


def _log_processing_diagnostics(raw_values: List[float], processing: dict, current: np.ndarray, envelope: np.ndarray, features: dict) -> None:
    if not raw_values:
        return

    raw = np.asarray(raw_values, dtype=np.float64)
    likely_input_unit = detect_likely_input_unit(raw)
    configured_input_unit = (processing["input_unit"] or "V").strip().upper()

    print(
        "[peak-envelope] inputUnit=%s raw[min=%.4f max=%.4f mean=%.4f] virtualGround=%.4f ctRatio=%.4f burdenOhm=%.4f "
        "current[min=%.4f max=%.4f mean=%.4f] currentRms=%.4f envelopeMean=%.4f envelopePeak=%.4f envelopeP95=%.4f envelopeMax=%.4f"
        % (
            configured_input_unit,
            float(np.min(raw)),
            float(np.max(raw)),
            float(np.mean(raw)),
            float(processing["virtual_ground"]),
            float(processing["ct_ratio"]),
            float(processing["burden_ohm"]),
            float(np.min(current)) if current.size else 0.0,
            float(np.max(current)) if current.size else 0.0,
            float(np.mean(current)) if current.size else 0.0,
            float(features["currentRms"]),
            float(features["envelopeMean"]),
            float(features["envelopePeak"]),
            float(features["envelopeP95"]),
            float(features["envelopeMax"]),
        )
    )

    if configured_input_unit == "V" and likely_input_unit == "ADC":
        print("[signal][warning] SIGNATURE_INPUT_UNIT=V but raw values look like ADC codes")
    elif configured_input_unit == "ADC" and likely_input_unit == "V":
        print("[signal][warning] SIGNATURE_INPUT_UNIT=ADC but raw values look like volts")

    if features["currentRms"] > 100.0:
        print("[signal][warning] currentRms exceeds 100 A; check input unit and conversion settings")
    if features["envelopePeak"] < features["envelopeMean"]:
        print("[peak-envelope][warning] envelopePeak is lower than envelopeMean")
    if features["envelopePeak"] < features["currentRms"] * 0.8:
        print("[peak-envelope][warning] envelopePeak is suspiciously low relative to currentRms")
    if features["envelopePeak"] > 0 and features["envelopeMax"] / features["envelopePeak"] >= 1.5:
        print("[peak-envelope][warning] envelopeMax is much higher than envelopePeak; possible spike outlier")


def match_against_pattern_window(
    input_values: List[float],
    pattern: Pattern,
    window_index: int,
    index_tolerance: int = 1
) -> Optional[MatchCandidate]:
    if len(input_values) != pattern.count:
        return None

    if not pattern.windows:
        return None

    input_processing = {
        "input_unit": config.SIGNATURE_INPUT_UNIT,
        "virtual_ground": config.SIGNATURE_VIRTUAL_GROUND_V,
        "ct_ratio": config.SIGNATURE_CT_RATIO,
        "burden_ohm": config.SIGNATURE_BURDEN_OHM,
        "adc_reference_v": config.SIGNATURE_ADC_REFERENCE_V,
        "adc_resolution_bits": config.SIGNATURE_ADC_RESOLUTION_BITS,
    }
    pattern_processing = _resolve_pattern_processing(pattern)

    input_current = values_to_current(input_values, input_processing)
    input_envelope = build_current_envelope(
        input_current,
        raw_smoothing=config.SIGNATURE_RAW_SMOOTHING_ENABLED,
        envelope_smoothing_window=config.SIGNATURE_ENVELOPE_SMOOTHING_WINDOW,
    )
    input_features = compute_window_features(input_current)
    _log_processing_diagnostics(input_values, input_processing, input_current, input_envelope, input_features)
    x = normalize_signal(input_envelope) if pattern.normalize else input_envelope
    x_d = derivative_signal(x)
    input_load_vector = build_load_feature_vector(input_current)

    windows_len = len(pattern.windows)
    if windows_len == 0:
        return None
    if window_index < 0:
        return None
    if window_index >= windows_len:
        return None

    candidate_indices = {
        idx
        for idx in range(window_index - index_tolerance, window_index + index_tolerance + 1)
        if 0 <= idx < windows_len
    }

    best_match: MatchCandidate | None = None
    for idx in sorted(candidate_indices):
        ref_values = pattern.windows[idx]
        if len(ref_values) != pattern.count:
            continue

        ref_current = values_to_current(ref_values, pattern_processing)
        ref_envelope = build_current_envelope(
            ref_current,
            raw_smoothing=config.SIGNATURE_RAW_SMOOTHING_ENABLED,
            envelope_smoothing_window=config.SIGNATURE_ENVELOPE_SMOOTHING_WINDOW,
        )
        ref_features = compute_window_features(ref_current)
        y = normalize_signal(ref_envelope) if pattern.normalize else ref_envelope
        y_d = derivative_signal(y)
        ref_load_vector = build_load_feature_vector(ref_current)

        distance_shape = dtw_distance(x, y, window_ratio=0.15)
        distance_derivative = dtw_distance(x_d, y_d, window_ratio=0.2)
        rms_distance = abs(input_load_vector[0] - ref_load_vector[0]) / max(ref_load_vector[0], 1e-9)
        peak_distance = abs(input_load_vector[1] - ref_load_vector[1]) / max(ref_load_vector[1], 1e-9)
        mean_distance = abs(input_load_vector[2] - ref_load_vector[2]) / max(ref_load_vector[2], 1e-9)

        rms_distance = min(float(rms_distance), 4.0)
        peak_distance = min(float(peak_distance), 4.0)
        mean_distance = min(float(mean_distance), 4.0)
        amplitude_distance = (
            0.45 * rms_distance
            + 0.40 * peak_distance
            + 0.15 * mean_distance
        )

        if config.SIGNATURE_USE_AMPLITUDE_FEATURE:
            total_weight = (
                config.SIGNATURE_SHAPE_WEIGHT
                + config.SIGNATURE_DERIVATIVE_WEIGHT
                + config.SIGNATURE_AMPLITUDE_WEIGHT
            ) or 1.0
            distance = (
                config.SIGNATURE_SHAPE_WEIGHT * distance_shape
                + config.SIGNATURE_DERIVATIVE_WEIGHT * distance_derivative
                + config.SIGNATURE_AMPLITUDE_WEIGHT * amplitude_distance
            ) / total_weight
        else:
            distance = 0.7 * distance_shape + 0.3 * distance_derivative

        candidate = MatchCandidate(
            patternId=pattern.patternId,
            className=pattern.className,
            dtwDistance=float(distance),
            similarity=distance_to_similarity(distance, alpha=8.0),
            currentRms=input_features["currentRms"],
            envelopeMean=input_features["envelopeMean"],
            envelopePeak=input_features["envelopePeak"],
            envelopeMax=input_features["envelopeMax"],
            envelopeP95=input_features["envelopeP95"],
            amplitudeDistance=amplitude_distance,
        )

        if best_match is None or candidate.dtwDistance < best_match.dtwDistance:
            best_match = candidate

    return best_match
