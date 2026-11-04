using UnityEngine;

public class HudManager : MonoBehaviour
{
    public static HudManager Instance { get; private set; } 
    
    [Header("UI Objects to Toggle")]
    [Tooltip("Drag the controls panel/text GameObject here")]
    [SerializeField] private GameObject controlsHUD;

    [Tooltip("Drag the Speed/Limit HUD GameObject here")]
    [SerializeField] private GameObject speedHUD;

    private void Awake()
    {
        if (Instance != null && Instance != this)
            Destroy(gameObject);
        else
            Instance = this;
    }

    void Start()
    {
        // Initial State: Controls ON, Speed OFF
        SetHudVisibility(showControls: true, showSpeed: false);
    }

    public void SetHudVisibility(bool showControls, bool showSpeed)
    {
        if (controlsHUD != null)
            controlsHUD.SetActive(showControls);

        if (speedHUD != null)
            speedHUD.SetActive(showSpeed);
    }
} 
