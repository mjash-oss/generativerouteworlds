using UnityEngine;
using HutongGames.PlayMaker;

public class ReportPlayMakerRelay : MonoBehaviour
{
    [SerializeField] private PlayMakerFSM lifecycleFsm;
    
    public void OnWelcomeContinue()
    {
        if (lifecycleFsm != null)
            lifecycleFsm.SendEvent("WELCOME_CONTINUE");
        else
            Debug.LogError("Lifecycle FSM is not assigned.", this);
    }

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
    
    public void OnAssayCompleted()
    {
    	Debug.Log("Assay completed event received.", this);

    	if (lifecycleFsm != null)
    	    lifecycleFsm.SendEvent("ASSAY_COMPLETED");
    	else
        	Debug.LogError("Lifecycle FSM is not assigned.", this);
    }

     public void OnOutboxQueued(string payloadId)
	{
    	Debug.Log("Local outbox queued payload: " + payloadId, this);

    	if (lifecycleFsm != null)
        	lifecycleFsm.SendEvent("OUTBOX_QUEUED");
    	else
        	Debug.LogError("Lifecycle FSM is not assigned.", this);
	}

	public void OnOutboxFailed(string error)
	{
    		Debug.LogError("Outbox failed: " + error, this);

    	if (lifecycleFsm != null)
        	lifecycleFsm.SendEvent("OUTBOX_FAILED");
    	else
        	Debug.LogError("Lifecycle FSM is not assigned.", this);
	}
}
