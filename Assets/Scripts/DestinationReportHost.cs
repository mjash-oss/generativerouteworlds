using UnityEngine;
using HutongGames.PlayMaker;
using Popmem.Domain;
using Popmem.Runtime.Report.Unity;

public class DestinationReportHost : MonoBehaviour
{
    [SerializeField] private PlayMakerFSM lifecycleFsm;
    [SerializeField] private PostDriveReportComponent report;

    // Called when the test destination has been reached.
    public void ShowDestinationReport()
    {
        if (report == null)
        {
            Debug.LogError("Destination report: Report component is not assigned.", this);
            return;
        }

        if (lifecycleFsm == null)
        {
            Fail("Lifecycle FSM is not assigned.");
            return;
        }

        var runId = lifecycleFsm.FsmVariables.GetFsmString("RunId");
        if (runId == null || string.IsNullOrWhiteSpace(runId.Value))
        {
            Fail("The lifecycle FSM needs a non-empty RunId variable.");
            return;
        }

        if (report.request == null)
        {
            Fail("The report request is missing.");
            return;
        }

        report.request.run_id = runId.Value;

        // QA rule: reaching the tree is a successful test drive.
        report.request.successful = true;

        // Temporary QA mode. Introduction-specific guidance is not connected yet.
        report.request.mode = RunMode.Normal;

        // Keep the request's existing incident list and scoring policy.
        report.ShowReport();
    }

    private void Fail(string message)
    {
        Debug.LogError("Destination report: " + message, this);
        report.failed.Invoke("report-setup");
    }
}
