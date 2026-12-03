using System;
using System.Collections.Generic;
using Popmem.Domain;
using Popmem.Runtime.Report;
using Popmem.Runtime.Report.Unity;
using UnityEngine;
using HutongGames.PlayMaker;
using UnityEngine.SceneManagement;

public class TutorialSpeedReporthost : MonoBehaviour
{
    [SerializeField] private Speed speedTracker;
    [SerializeField] private PostDriveReportComponent report;
    [SerializeField] private PlayMakerFSM tutorialFsm;

    private string attemptId;
    private bool attemptStarted;
    private bool collectingIncidents;
    private bool attemptHadInfraction;
    private float attemptStartTime;

    private readonly List<IncidentRecord> coneIncidents =
        new List<IncidentRecord>();

    private readonly HashSet<ConeHitDetector> conesHit =
        new HashSet<ConeHitDetector>();

    public void BeginTutorialAttempt()
    {
        attemptStarted = false;
        collectingIncidents = false;

        if (speedTracker == null || report == null)
        {
            Debug.LogError(
                "Tutorial report host: assign Speed and Report.",
                this
            );
            return;
        }

        coneIncidents.Clear();
        conesHit.Clear();
        attemptHadInfraction = false;

        attemptId = "tutorial-" + Guid.NewGuid().ToString("N");
        attemptStartTime = Time.time;

        speedTracker.BeginAttempt();

        if (!speedTracker.IsTracking)
        {
            Debug.LogError(
                "Tutorial attempt did not start: speed tracking is unavailable.",
                this
            );
            return;
        }

        attemptStarted = true;
        collectingIncidents = true;

        Debug.Log("Tutorial attempt ID: " + attemptId, this);
    }

    // Called by a cone detector when the player enters its trigger.
    public void RecordConeHit(ConeHitDetector cone)
    {
        if (!collectingIncidents || cone == null)
            return;

        // Only record each cone once during this attempt.
        if (!conesHit.Add(cone))
            return;

        coneIncidents.Add(new IncidentRecord
        {
            incident_id = attemptId + "-cone-" + coneIncidents.Count,
            category = "collision",
            source = "tutorial-cone-trigger-qa",
            reason = "Player entered a cone's contact trigger.",
            elapsed_s = Time.time - attemptStartTime
        });

        Debug.Log("Tutorial cone trigger recorded: " + cone.name, cone);
    }

    public void ShowTutorialReport()
    {
        if (!attemptStarted || speedTracker == null || report == null)
        {
            Debug.LogError(
                "Tutorial report host: attempt was not started, or a reference is missing.",
                this
            );
            return;
        }

        if (!speedTracker.IsTracking)
        {
            Debug.LogError(
                "Cannot report a clean attempt: speed tracking is not active.",
                this
            );
            return;
        }

        collectingIncidents = false;
        speedTracker.EndAttempt();

        var incidents = new List<IncidentRecord>(coneIncidents);
        float[] startTimes = speedTracker.GetSpeedingStartTimes();

        for (int i = 0; i < startTimes.Length; i++)
        {
            incidents.Add(new IncidentRecord
            {
                incident_id = attemptId + "-speed-" + (i + 1),
                category = "speeding",
                source = "tutorial-speed-detector-qa",
                reason = "Vehicle speed exceeded the current displayed limit.",
                elapsed_s = startTimes[i]
            });
        }

        attemptHadInfraction = incidents.Count > 0;

        report.request = new DrivingReportRequest
        {
            run_id = attemptId,
            mode = RunMode.DrivingSchool,
            successful = true, // Reached the endpoint; pass is decided separately.
            incidents = incidents.ToArray(),
            policy = new ScorePolicy()
        };

        Debug.Log(
            $"Showing tutorial report: {startTimes.Length} speeding interval(s), " +
            $"{coneIncidents.Count} cone trigger(s).",
            this
        );

        report.ShowReport();
    }

    public void OnPracticeReportContinued()
    {
        if (!attemptStarted || tutorialFsm == null)
        {
            Debug.LogError(
                "Cannot route tutorial result: attempt or tutorial FSM is missing.",
                this
            );
            return;
        }

        attemptStarted = false;

        if (attemptHadInfraction)
            tutorialFsm.SendEvent("TUTORIAL_RETRY_REQUIRED");
        else
            tutorialFsm.SendEvent("TUTORIAL_PASSED");
    }

    public void RestartTutorial()
    {
        Scene currentScene = SceneManager.GetActiveScene();

        if (currentScene.buildIndex < 0)
        {
            Debug.LogError(
                "Cannot reload tutorial: add this scene to Unity's build scene list.",
                this
            );
            return;
        }

        SceneManager.LoadScene(currentScene.buildIndex);
    }

    public void QuitTutorial()
    {
        Debug.Log("Quit requested. Application.Quit works in a standalone build.", this);
        Application.Quit();
    }
}
