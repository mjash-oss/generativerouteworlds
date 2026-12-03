using UnityEngine;

public class ConeHitDetector : MonoBehaviour
{
    [SerializeField] private Rigidbody playerVehicle;
    [SerializeField] private TutorialSpeedReporthost tutorialHost;

    private void OnCollisionEnter(Collision collision)
    {
        if (playerVehicle == null || tutorialHost == null)
        {
            Debug.LogError(
                "Cone detector: assign the player Rigidbody and tutorial host.",
                this
            );
            return;
        }

        // Ignore the ground and other objects; only record player contact.
        if (collision.collider.attachedRigidbody != playerVehicle)
            return;

        tutorialHost.RecordConeHit(this);
    }
}
