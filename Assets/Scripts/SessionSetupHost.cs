using System;
using HutongGames.PlayMaker;
using UnityEngine;

public class SessionSetupHost : MonoBehaviour
{
    [SerializeField] private PlayMakerFSM lifecycleFsm;

    // Call once when deliberately starting a NEW drive.
    public void PrepareNewRun()
    {
        if (lifecycleFsm == null)
        {
            Debug.LogError("Session setup: Lifecycle FSM is not assigned.", this);
            return;
        }

        var vars = lifecycleFsm.FsmVariables;
        var runId = vars.GetFsmString("RunId");
        var mode = vars.GetFsmString("SelectedMode");
        var profile = vars.GetFsmString("ProfileId");
        var world = vars.GetFsmString("WorldId");
        var day = vars.GetFsmInt("StudyDay");
        var session = vars.GetFsmInt("SessionNumber");

        if (runId == null || mode == null || profile == null ||
            world == null || day == null || session == null)
        {
            Fail("One or more required FSM variables are missing.");
            return;
        }

        if (mode.Value != "Introduction" && mode.Value != "Normal")
        {
            Fail("Select Introduction or Normal before starting.");
            return;
        }

        if (string.IsNullOrWhiteSpace(profile.Value) ||
            string.IsNullOrWhiteSpace(world.Value) ||
            day.Value < 1 || session.Value < 1)
        {
            Fail("Profile, world, study day, or session number is invalid.");
            return;
        }

        runId.Value = "run-" + Guid.NewGuid().ToString("N");

        Debug.Log(
            "New dummy run: " + runId.Value +
            " | Profile: " + profile.Value +
            " | World: " + world.Value +
            " | Day: " + day.Value +
            " | Session: " + session.Value +
            " | Mode: " + mode.Value,
            this
        );

        lifecycleFsm.SendEvent("SESSION_READY");
    }

    private void Fail(string message)
    {
        Debug.LogError("Session setup: " + message, this);
        lifecycleFsm.SendEvent("SESSION_SETUP_FAILED");
    }
}
