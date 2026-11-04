using UnityEngine;

public class HudZoneTrigger : MonoBehaviour
{
    [Header("UI State For This Zone")]
    [SerializeField] private bool showControls = false;
    [SerializeField] private bool showSpeed = false; 
    
    private void OnTriggerEnter(Collider other)
    { 
        //check if the centered the trigger 
        if (other.attachedRigidbody != null) 
        { 
             if (HudManager.Instance != null)
             { 
                 HudManager.Instance.SetHudVisibility(showControls, showSpeed);
	     } 
	 } 
     } 
}
