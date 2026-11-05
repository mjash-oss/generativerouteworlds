using UnityEngine;
using TMPro;

public class Speed : MonoBehaviour
{
    [Header("Vehicle")]
    [SerializeField] Rigidbody vehicle;
    
    [Header("UI Text")]
    [SerializeField] TMP_Text speedText;
    [SerializeField] TMP_Text limitText;
    
    [Header("Settings")]
    [SerializeField] private float startingLimitKph = 15f; 
    
    private float currentLimitKph;
    private float kph;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() { SetLimit(startingLimitKph); }
    
    public void SetLimit(float newLimit)
    {
        currentLimitKph = newLimit;
        if (limitText != null)
        { 
            limitText.text = $"Limit {newLimit:0} km/h";
        } 
    }

    // Update is called once per frame
    void Update()
    {
    	if (vehicle == null) return; 
    	
        float kph = vehicle.linearVelocity.magnitude * 3.6f;
        bool isSpeeding = kph > currentLimitKph; 
        
        if (speedText != null) 
        { 
        	speedText.text = $"{kph:0} km/h";
        	speedText.color = isSpeeding? Color.red : Color.white;
        } 
        
        if (limitText != null) 
        { 
        	limitText.color = isSpeeding ? Color.red : Color.white;
        } 
    }
}
