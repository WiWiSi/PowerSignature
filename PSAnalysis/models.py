from typing import List, Optional

from pydantic import BaseModel


class Pattern(BaseModel):
    patternId: str
    className: str
    sampleRateHz: int
    count: int
    virtualGround: float = 0.0
    inputUnit: str = "V"
    unit: str = "V"
    ctRatio: float = 2000.0
    burdenOhm: float = 33.0
    adcReferenceV: float = 3.3
    adcResolutionBits: int = 12
    preprocessingVersion: str = "current-peak-envelope-v1"
    normalize: bool = True
    windows: List[List[float]]


class MatchRequest(BaseModel):
    requestId: str
    processId: str
    windowIndex: int
    deviceId: str
    sampleRateHz: int
    count: int
    values: List[float]


class MatchCandidate(BaseModel):
    patternId: str
    className: str
    dtwDistance: float
    similarity: float
    currentRms: Optional[float] = None
    envelopeMean: Optional[float] = None
    envelopePeak: Optional[float] = None
    envelopeMax: Optional[float] = None
    envelopeP95: Optional[float] = None
    amplitudeDistance: Optional[float] = None


class MatchResponse(BaseModel):
    requestId: str
    processId: str
    windowIndex: int
    predictedClass: str
    isUnknown: bool
    similarity: float
    dtwDistance: float
    bestPatternId: Optional[str]
    bestSimilarityGap: float
    matchedPatternsCount: int
    method: str
    currentRms: Optional[float] = None
    envelopeMean: Optional[float] = None
    envelopePeak: Optional[float] = None
    envelopeMax: Optional[float] = None
    envelopeP95: Optional[float] = None
    amplitudeDistance: Optional[float] = None
    candidates: List[MatchCandidate]
