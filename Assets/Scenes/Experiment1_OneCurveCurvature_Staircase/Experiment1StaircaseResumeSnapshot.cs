using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class Experiment1StaircaseResumeSnapshot
{
    public int SchemaVersion = 3;
    public string ExperimentName = "Experiment1_OneCurveCurvature_Staircase";
    public string StaircaseProfileVersion = Experiment1StaircaseDefaults.StaircaseProfileVersion;
    public string VisualRangeProfile = Experiment1StaircaseDefaults.VisualRangeProfile;
    public string MethodProfile = "PositionOnly";
    public int TrackCount = Experiment1StaircaseDefaults.TrackCount;
    public string StepSchedule = "0.32_0.08_0.02";
    public string VisualReferenceWidthMode = "Fixed50";
    public string RRangeMode = "Fixed";
    public string RMinRule = "Fixed5";
    public string RSemicircleRule = "Fixed25";
    public string RMaxByW = "";
    public string LowStartRule = "Fixed1000";
    public string GuideRangeMode = "Fixed70";
    public string GuideRangeByW = "";
    public string GuideHalfRangeByW = "";
    public string HapticFocusProfile = "Fixed";
    public string HapticFocusSecByW = "";
    public float RDisplayMinMm = Experiment1StaircaseDefaults.DisplayRadiusMinMm;
    public float RDisplaySemicircleMm = Experiment1StaircaseDefaults.DisplayRadiusSemicircleMm;
    public float RDisplayMaxMm = Experiment1StaircaseDefaults.DisplayRadiusMaxMm;
    public float HighStartRDisplayMm = Experiment1StaircaseDefaults.HighStartRDisplayMm;
    public float LowStartRDisplayMm = Experiment1StaircaseDefaults.LowStartRDisplayMm;
    public int EndpointCensorFinishThreshold = Experiment1StaircaseDefaults.EndpointCensorFinishThreshold;
    public float GuideRangeMm = 70.0f;
    public float GuideHalfRangeMm = 35.0f;
    public float GuideSpeedMmPerSec = 40.0f;
    public int GuideCycles = 2;
    public float GuideRoundTrips = 1.5f;
    public float HapticFocusSec = 5.5f;
    public float EndpointPauseSec = 0.1f;
    public float FingerRadiusMm = 7.8f;
    public float GapM = -0.006f;
    public string PlaneYz = "0|0.21115|0";
    public string ParticipantId;
    public string SessionId;
    public int RandomSeed;

    public Experiment1StaircaseTrialState CurrentState;
    public int CurrentStage;
    public int StageOrderIndex;
    public int StageCursor;
    public int GlobalTrialIndex;

    public int ActiveTrackId;
    public string SelectedResponseCode;
    public string SelectedResponseKey;
    public string SelectedResponseLabel;

    public List<int> CompletedBreakStages = new List<int>();

    public float ApproxProgressPercent;
    public float CompletedProgressUnits;
    public float TotalProgressUnits;

    public string RandomizationCsvPath;
    public string RandomizationCsvIdentifier;

    public string CurrentCsvPath;
    public string ResumedFromCsvPath;
    public string ResumedFromSnapshotPath;

    public string SavedAt;
    public string SnapshotReason;

    public List<Experiment1StaircaseTrackResumeSnapshot> Tracks = new List<Experiment1StaircaseTrackResumeSnapshot>();
}

[Serializable]
public sealed class Experiment1StaircaseTrackResumeSnapshot
{
    public int TrackId;
    public int TrackOrderId;
    public int ConditionId;
    public Experiment1Method Method;
    public float StimulusWidthMm;
    public float ThetaMaxDeg;
    public float ThetaMaxRad;
    public Experiment1StartType StartType;
    public float VisualReferenceWidthMm = Experiment1StaircaseDefaults.VisualReferenceWidthMm;

    public float CurrentX;
    public Experiment1StaircaseDirection PreviousDirection;
    public float CurrentStepX;
    public int ReversalCount;
    public List<float> ReversalXs = new List<float>();
    public List<float> ReversalRDisplayMm = new List<float>();

    public Experiment1StaircaseTrackState TrackState;
    public Experiment1StaircaseFinishReason FinishReason;

    public float TrackPSEX;
    public bool TrackPSEXWasNaN;
    public float TrackPSERDisplayMm;
    public bool TrackPSERDisplayMmWasNaN;
    public float TrackPSEMatchedVisualCurvature;
    public bool TrackPSEMatchedVisualCurvatureWasNaN;

    public int TrialsSinceLastReversal;

    public bool IsCensored;
    public string CensorType;
    public int ConsecutiveEndpointClampCount;
    public string LastEndpointClampType;
    public bool TrackPSEIsCensored;
    public string TrackPSECensorDirection;
    public float StepInitial = Experiment1StaircaseDefaults.StepInitialX;
    public float StepAfterFirstReversal = Experiment1StaircaseDefaults.StepAfterFirstReversalX;
    public float StepAfterSecondReversal = Experiment1StaircaseDefaults.StepAfterSecondReversalX;
    public float RDisplayMinMm = Experiment1StaircaseDefaults.DisplayRadiusMinMm;
    public float RDisplaySemicircleMm = Experiment1StaircaseDefaults.DisplayRadiusSemicircleMm;
    public float RDisplayMaxMm = Experiment1StaircaseDefaults.DisplayRadiusMaxMm;
    public float HighStartRDisplayMm = Experiment1StaircaseDefaults.HighStartRDisplayMm;
    public float LowStartRDisplayMm = Experiment1StaircaseDefaults.LowStartRDisplayMm;
    public float GuideRangeMm = 70.0f;
    public float GuideHalfRangeMm = 35.0f;
    public float GuideSpeedMmPerSec = 40.0f;
    public float GuideRoundTrips = 1.5f;
    public float HapticFocusSec = 5.5f;
    public float EndpointPauseSec = 0.1f;

    public int TotalResponseCountForTrack;
    public string LastResponseCode;
    public Experiment1StaircaseDirection LastDirectionAfterResponse;
    public int LastUpdatedGlobalTrialIndex;

    public static Experiment1StaircaseTrackResumeSnapshot Capture(Experiment1StaircaseTrack track)
    {
        var snapshot = new Experiment1StaircaseTrackResumeSnapshot
        {
            TrackId = track.TrackId,
            TrackOrderId = track.TrackOrderId,
            ConditionId = track.ConditionId,
            Method = track.Method,
            StimulusWidthMm = track.StimulusWidthMm,
            ThetaMaxDeg = track.ThetaMaxDeg,
            ThetaMaxRad = track.ThetaMaxRad,
            StartType = track.StartType,
            VisualReferenceWidthMm = track.VisualReferenceWidthMm,
            CurrentX = track.CurrentX,
            PreviousDirection = track.PreviousDirection,
            CurrentStepX = track.CurrentStepX,
            ReversalCount = track.ReversalCount,
            TrackState = track.TrackState,
            FinishReason = track.FinishReason,
            TrackPSEX = float.IsNaN(track.TrackPSEX) ? 0.0f : track.TrackPSEX,
            TrackPSEXWasNaN = float.IsNaN(track.TrackPSEX),
            TrackPSERDisplayMm = float.IsNaN(track.TrackPSERDisplayMm) ? 0.0f : track.TrackPSERDisplayMm,
            TrackPSERDisplayMmWasNaN = float.IsNaN(track.TrackPSERDisplayMm),
            TrackPSEMatchedVisualCurvature = float.IsNaN(track.TrackPSEMatchedVisualCurvature) ? 0.0f : track.TrackPSEMatchedVisualCurvature,
            TrackPSEMatchedVisualCurvatureWasNaN = float.IsNaN(track.TrackPSEMatchedVisualCurvature),
            TrialsSinceLastReversal = track.TrialsSinceLastReversal,
            IsCensored = track.IsCensored,
            CensorType = string.IsNullOrEmpty(track.CensorType) ? "None" : track.CensorType,
            ConsecutiveEndpointClampCount = track.ConsecutiveEndpointClampCount,
            LastEndpointClampType = string.IsNullOrEmpty(track.LastEndpointClampType) ? "None" : track.LastEndpointClampType,
            TrackPSEIsCensored = track.TrackPSEIsCensored,
            TrackPSECensorDirection = string.IsNullOrEmpty(track.TrackPSECensorDirection) ? "None" : track.TrackPSECensorDirection,
            StepInitial = track.StepInitial,
            StepAfterFirstReversal = track.StepAfterFirstReversal,
            StepAfterSecondReversal = track.StepAfterSecondReversal,
            RDisplayMinMm = track.RDisplayMinMm,
            RDisplaySemicircleMm = track.RDisplaySemicircleMm,
            RDisplayMaxMm = track.RDisplayMaxMm,
            HighStartRDisplayMm = track.HighStartRDisplayMm,
            LowStartRDisplayMm = track.LowStartRDisplayMm,
            GuideRangeMm = track.GuideRangeMm,
            GuideHalfRangeMm = track.GuideHalfRangeMm,
            GuideSpeedMmPerSec = track.GuideSpeedMmPerSec,
            GuideRoundTrips = track.GuideRoundTrips,
            HapticFocusSec = track.HapticFocusSec,
            EndpointPauseSec = track.EndpointPauseSec,
            TotalResponseCountForTrack = track.TotalResponseCountForTrack,
            LastResponseCode = track.LastResponseCode,
            LastDirectionAfterResponse = track.LastDirectionAfterResponse,
            LastUpdatedGlobalTrialIndex = track.LastUpdatedGlobalTrialIndex,
        };

        if (track.ReversalXs != null)
        {
            snapshot.ReversalXs.AddRange(track.ReversalXs);
            for (var i = 0; i < track.ReversalXs.Count; i++)
            {
                snapshot.ReversalRDisplayMm.Add(track.RadiusDisplayMmForX(track.ReversalXs[i]));
            }
        }

        return snapshot;
    }

    public Experiment1StaircaseTrack ToTrack()
    {
        var track = new Experiment1StaircaseTrack(
            TrackId,
            ConditionId,
            Method,
            StimulusWidthMm,
            ThetaMaxDeg,
            StartType,
            TrackOrderId);

        track.ConfigureProfile(
            VisualReferenceWidthMm,
            RDisplayMinMm,
            RDisplaySemicircleMm,
            RDisplayMaxMm,
            HighStartRDisplayMm,
            LowStartRDisplayMm,
            StepInitial,
            StepAfterFirstReversal,
            StepAfterSecondReversal,
            CurrentX,
            false);
        track.ConfigureGuideProfile(
            GuideRangeMm,
            GuideHalfRangeMm,
            GuideSpeedMmPerSec,
            GuideRoundTrips,
            HapticFocusSec,
            EndpointPauseSec);
        track.CurrentX = Mathf.Clamp01(CurrentX);
        track.PreviousDirection = PreviousDirection;
        track.CurrentStepX = CurrentStepX;
        track.ReversalCount = ReversalCount;
        track.ReversalXs = ReversalXs != null ? new List<float>(ReversalXs) : new List<float>();
        track.TrackState = TrackState;
        track.FinishReason = FinishReason;
        track.TrackPSEX = TrackPSEXWasNaN ? float.NaN : TrackPSEX;
        track.TrackPSERDisplayMm = TrackPSERDisplayMmWasNaN ? float.NaN : TrackPSERDisplayMm;
        track.TrackPSEMatchedVisualCurvature = TrackPSEMatchedVisualCurvatureWasNaN
            ? float.NaN
            : TrackPSEMatchedVisualCurvature;
        track.TrialsSinceLastReversal = TrialsSinceLastReversal;
        track.IsCensored = IsCensored;
        track.CensorType = string.IsNullOrEmpty(CensorType) ? "None" : CensorType;
        track.ConsecutiveEndpointClampCount = ConsecutiveEndpointClampCount;
        track.LastEndpointClampType = string.IsNullOrEmpty(LastEndpointClampType) ? "None" : LastEndpointClampType;
        track.TrackPSEIsCensored = TrackPSEIsCensored;
        track.TrackPSECensorDirection = string.IsNullOrEmpty(TrackPSECensorDirection) ? "None" : TrackPSECensorDirection;
        track.TotalResponseCountForTrack = TotalResponseCountForTrack;
        track.LastResponseCode = LastResponseCode;
        track.LastDirectionAfterResponse = LastDirectionAfterResponse;
        track.LastUpdatedGlobalTrialIndex = LastUpdatedGlobalTrialIndex;
        return track;
    }
}
