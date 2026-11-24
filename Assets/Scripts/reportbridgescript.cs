using UnityEngine;
using HutongGames.PlayMaker;

public class ReportPlayMakerRelay : MonoBehaviour
{
    [SerializeField] private PlayMakerFSM lifecycleFsm;

    public void OnReportContinued()
    {
        if (lifecycleFsm != null)
            lifecycleFsm.SendEvent("REPORT_CONTINUED");
    }

    public void OnReportFailed(string errorCode)
    {
        Debug.LogError($"Report failed: {errorCode}", this);

        if (lifecycleFsm != null)
            lifecycleFsm.SendEvent("REPORT_FAILED");
    }
}
