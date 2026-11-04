using System.Collections;
using UnityEngine;
using TMPro;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class TutorialManager : MonoBehaviour
{
    [Header("UI references")]
    [SerializeField] private CanvasGroup introPanelCanvasGroup;
    [SerializeField] private TMP_Text promptText;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip introVoiceover;

    [Header("Car Control to Freeze")]
    [Tooltip("Drag your car controller script here so the car cannot move before starting.")]
    [SerializeField] private MonoBehaviour carControllerScript;
    [SerializeField] private Rigidbody carRigidbody;

    [Header("Settings")]
    [SerializeField] private float fadeSpeed = 1.5f;

    private bool tutorialStarted = false;

    // Start is called once before the first frame update
    void Start()
    {
        if (carControllerScript != null)
            carControllerScript.enabled = false;

        if (carRigidbody != null)
            carRigidbody.isKinematic = true;

        if (audioSource != null && introVoiceover != null)
        {
            audioSource.PlayOneShot(introVoiceover);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!tutorialStarted &&
            (Input.GetKeyDown(KeyCode.Space) ||
             Input.GetKeyDown(KeyCode.Return)))
        {
            StartDriving();
        }
    }
    
    private bool WasSpacePressed()
    { 
#if ENABLE_INPUT_SYSTEM
	if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
	{ 
		return true;
	} 
#endif
	return Input.GetKeyDown(KeyCode.Space);
     } 

    public void StartDriving()
    {
        if (tutorialStarted)
            return;

        tutorialStarted = true;

        StartCoroutine(FadeOutIntro());
    }

    private IEnumerator FadeOutIntro()
    {
        if (carRigidbody != null)
            carRigidbody.isKinematic = false;

        if (carControllerScript != null)
            carControllerScript.enabled = true;

        if (introPanelCanvasGroup != null)
        {
            introPanelCanvasGroup.blocksRaycasts = false;
            introPanelCanvasGroup.interactable = false;

            while (introPanelCanvasGroup.alpha > 0f)
            {
                introPanelCanvasGroup.alpha = Mathf.MoveTowards(
                    introPanelCanvasGroup.alpha,
                    0f,
                    Time.deltaTime * fadeSpeed
                );

                yield return null;
            }

            introPanelCanvasGroup.gameObject.SetActive(false);
        }
    }
}

