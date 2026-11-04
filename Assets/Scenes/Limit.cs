using UnityEngine;

public class Limit : MonoBehaviour
{
    [SerializeField] private float limitKph = 40f;
    [SerializeField] Speed hud;
    
    private void OnTriggerEnter(Collider other)
    { 
    	if (other.attachedRigidbody != null)
    	{ 
    		if (hud != null) 
    		{ 
    		
hud.SetLimit(limitKph);
		Debug.Log($"Speed limit updated to {limitKph} km/h!");
		} 
	} 
    }
} 
