using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class Experiment1StaircaseResumeSnapshot
{
    public int SchemaVersion = 2;
    public string ExperimentName = "Experiment1_OneCurveCurvature_Staircase";
    public string StaircaseProfileVersion = Experiment1StaircaseDefaults.StaircaseProfileVersion;
    public string VisualRangeProfile = Experiment1StaircaseDefaults.VisualRangeProfile;
    public float RDisplayMinMm = Experiment1StaircaseDefaults.DisplayRadiusMinMm;
    public float RDisplayMaxMm = Experiment1StaircaseDefaults.DisplayRadiusMaxMm;
    public float LowStartRDisplayMm = Experiment1StaircaseDefaults.LowStartRDisplayMm;
    public int EndpointCensorFinishThreshold = Experiment1StaircaseDefaults.EndpointCensorFinishThreshold;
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
    public float RDisplayMinMm = Experiment1StaircaseDefaults.DisplayRadiusMinMm;
    public float RDisplayMaxMm = Experiment1StaircaseDefaults.DisplayRadiusMaxMm;
    public float LowStartRDisplayMm = Experiment1StaircaseDefaults.LowStartRDisplayMm;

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
            RDisplayMinMm = Experiment1StaircaseDefaults.DisplayRadiusMinMm,
            RDisplayMaxMm = Experiment1StaircaseDefaults.DisplayRadiusMaxMm,
            LowStartRDisplayMm = Experiment1StaircaseDefaults.LowStartRDisplayMm,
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
                snapshot.ReversalRDisplayMm.Add(Experiment1StaircaseTrack.RadiusDisplayMmFromX(track.ReversalXs[i]));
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
