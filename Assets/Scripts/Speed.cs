using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Speed : MonoBehaviour
{
    [Header("Vehicle")]
    [SerializeField] private Rigidbody vehicle;

    [Header("UI Text")]
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text limitText;

    [Header("Settings")]
    [SerializeField] private float startingLimitKph = 15f;

    private float currentLimitKph;
    private bool tracking;
    private bool currentlySpeeding;
    private float attemptStartTime;

    private readonly List<float> speedingStartTimes = new List<float>();

    public bool SpedDuringAttempt { get; private set; }
    public bool IsTracking => tracking && isActiveAndEnabled;
    public float PeakSpeedKph { get; private set; }

    // A copy of the measured start times, in seconds since the attempt began.
    public float[] GetSpeedingStartTimes()
    {
        return speedingStartTimes.ToArray();
    }

    private void Awake()
    {
        SetLimit(startingLimitKph);
    }

    public void SetLimit(float newLimit)
    {
        currentLimitKph = newLimit;

        if (limitText != null)
            limitText.text = $"Limit {newLimit:0} km/h";
    }

    public void BeginAttempt()
    {
    	tracking = false; 
        if (vehicle == null)
        {
            Debug.LogError("Speed tracking cannot start: Vehicle is not assigned.", this);
            return;
        }

        speedingStartTimes.Clear();
        SpedDuringAttempt = false;
        PeakSpeedKph = 0f;
        currentlySpeeding = false;
        attemptStartTime = Time.time;
        tracking = true;

        Debug.Log("Tutorial speed tracking started.", this);
    }

    public void EndAttempt()
    {
        tracking = false;

        Debug.Log(
            $"Tutorial speed result: sped={SpedDuringAttempt}, " +
            $"intervals={speedingStartTimes.Count}, " +
            $"peak={PeakSpeedKph:0.0} km/h",
            this
        );
    }

    private void Update()
    {
        if (vehicle == null)
            return;

        float kph = vehicle.linearVelocity.magnitude * 3.6f;
        bool isSpeeding = kph > currentLimitKph;

        if (speedText != null)
        {
            speedText.text = $"{kph:0} km/h";
            speedText.color = isSpeeding ? Color.red : Color.white;
        }

        if (limitText != null)
            limitText.color = isSpeeding ? Color.red : Color.white;

        if (!tracking)
            return;

        PeakSpeedKph = Mathf.Max(PeakSpeedKph, kph);

        if (isSpeeding)
        {
            SpedDuringAttempt = true;

            if (!currentlySpeeding)
                speedingStartTimes.Add(Time.time - attemptStartTime);
        }

        currentlySpeeding = isSpeeding;
    }
}
