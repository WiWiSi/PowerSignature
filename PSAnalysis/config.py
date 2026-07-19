import os


def _get_str(name: str, default: str) -> str:
    value = os.getenv(name)
    return value.strip() if value and value.strip() else default


def _get_float(name: str, default: float) -> float:
    value = os.getenv(name)
    if value is None:
        return default
    try:
        return float(value)
    except ValueError:
        print(f"[config] Invalid float for {name!r}: {value!r}. Using default {default}.")
        return default


def _get_int(name: str, default: int) -> int:
    value = os.getenv(name)
    if value is None:
        return default
    try:
        return int(value)
    except ValueError:
        print(f"[config] Invalid int for {name!r}: {value!r}. Using default {default}.")
        return default


def _get_bool(name: str, default: bool) -> bool:
    value = os.getenv(name)
    if value is None:
        return default
    normalized = value.strip().lower()
    if normalized in {"1", "true", "yes", "on"}:
        return True
    if normalized in {"0", "false", "no", "off"}:
        return False
    print(f"[config] Invalid bool for {name!r}: {value!r}. Using default {default}.")
    return default


SIGNATURE_INPUT_UNIT = _get_str("SIGNATURE_INPUT_UNIT", "V")
SIGNATURE_UNIT = _get_str("SIGNATURE_UNIT", "V")
SIGNATURE_VIRTUAL_GROUND_V = _get_float("SIGNATURE_VIRTUAL_GROUND_V", 1.65)
SIGNATURE_CT_RATIO = _get_float("SIGNATURE_CT_RATIO", 2000.0)
SIGNATURE_BURDEN_OHM = _get_float("SIGNATURE_BURDEN_OHM", 33.0)
SIGNATURE_ADC_REFERENCE_V = _get_float("SIGNATURE_ADC_REFERENCE_V", 3.3)
SIGNATURE_ADC_RESOLUTION_BITS = _get_int("SIGNATURE_ADC_RESOLUTION_BITS", 12)
SIGNATURE_PREPROCESSING_VERSION = _get_str("SIGNATURE_PREPROCESSING_VERSION", "current-peak-envelope-v1")
SIGNATURE_RAW_SMOOTHING_ENABLED = _get_bool("SIGNATURE_RAW_SMOOTHING_ENABLED", True)
SIGNATURE_ENVELOPE_SMOOTHING_WINDOW = _get_int("SIGNATURE_ENVELOPE_SMOOTHING_WINDOW", 5)
SIGNATURE_PEAK_ENVELOPE_ENABLED = _get_bool("SIGNATURE_PEAK_ENVELOPE_ENABLED", True)
SIGNATURE_PEAK_ENVELOPE_METHOD = _get_str("SIGNATURE_PEAK_ENVELOPE_METHOD", "PERCENTILE")
SIGNATURE_PEAK_ENVELOPE_PERCENTILE = _get_float("SIGNATURE_PEAK_ENVELOPE_PERCENTILE", 95.0)
SIGNATURE_PEAK_CLIP_MAD_K = _get_float("SIGNATURE_PEAK_CLIP_MAD_K", 3.0)
SIGNATURE_PEAK_TREND_SMOOTHING_WINDOW = _get_int("SIGNATURE_PEAK_TREND_SMOOTHING_WINDOW", 3)
SIGNATURE_PEAK_USE_DYNAMIC_CLIP = _get_bool("SIGNATURE_PEAK_USE_DYNAMIC_CLIP", True)
SIGNATURE_USE_AMPLITUDE_FEATURE = _get_bool("SIGNATURE_USE_AMPLITUDE_FEATURE", True)
SIGNATURE_SHAPE_WEIGHT = _get_float("SIGNATURE_SHAPE_WEIGHT", 0.65)
SIGNATURE_DERIVATIVE_WEIGHT = _get_float("SIGNATURE_DERIVATIVE_WEIGHT", 0.25)
SIGNATURE_AMPLITUDE_WEIGHT = _get_float("SIGNATURE_AMPLITUDE_WEIGHT", 0.10)


def build_processing_metadata(overrides: dict | None = None) -> dict:
    overrides = overrides or {}
    return {
        "inputUnit": overrides.get("inputUnit", SIGNATURE_INPUT_UNIT),
        "unit": overrides.get("unit", SIGNATURE_UNIT),
        "virtualGround": overrides.get("virtualGround", SIGNATURE_VIRTUAL_GROUND_V),
        "ctRatio": overrides.get("ctRatio", SIGNATURE_CT_RATIO),
        "burdenOhm": overrides.get("burdenOhm", SIGNATURE_BURDEN_OHM),
        "adcReferenceV": overrides.get("adcReferenceV", SIGNATURE_ADC_REFERENCE_V),
        "adcResolutionBits": overrides.get("adcResolutionBits", SIGNATURE_ADC_RESOLUTION_BITS),
        "preprocessingVersion": overrides.get("preprocessingVersion", SIGNATURE_PREPROCESSING_VERSION),
    }
