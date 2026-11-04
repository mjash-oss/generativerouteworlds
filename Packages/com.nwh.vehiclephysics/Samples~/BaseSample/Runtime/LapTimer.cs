// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region

using NWH.Common.Vehicles;
using UnityEngine;
using UnityEngine.UI;

#endregion

namespace NWH.VehiclePhysics2.Demo
{
    public class LapTimer : MonoBehaviour
    {
        public float bestLapTime = 9999f;
        public Text  bestLapTimeText;

        public float currentLapTime = 9999f;
        public Text  currentLapTimeText;
        public float previousLapTime = 9999f;
        public Text  previousLapTimeText;

        private bool _started;
        private VehicleController _timedVehicle;


        private void Start()
        {
            currentLapTime  = 9999f;
            bestLapTime     = 9999f;
            previousLapTime = 9999f;
        }


        private void Update()
        {
            if (!_started)
            {
                return;
            }

            currentLapTime += Time.deltaTime;

            if (currentLapTimeText != null && currentLapTime < 9998f)
            {
                currentLapTimeText.text = currentLapTime.ToString("F2");
            }

            if (previousLapTimeText != null && previousLapTime < 9998f)
            {
                previousLapTimeText.text = previousLapTime.ToString("F2");
            }

            if (bestLapTimeText != null && bestLapTime < 9998f)
            {
                bestLapTimeText.text = bestLapTime.ToString("F2");
            }
        }


        private void OnTriggerEnter(Collider other)
        {
            Rigidbody attachedRigidbody = other.attachedRigidbody;
            VehicleController vehicle = attachedRigidbody != null
                                            ? attachedRigidbody.GetComponent<VehicleController>()
                                            : other.GetComponentInParent<VehicleController>();

            // The demo can contain several vehicles, trailers, and loose rigidbodies near the line. Time only
            // the vehicle currently selected by the player and keep one lap associated with one vehicle.
            if (vehicle == null || vehicle != Vehicle.ActiveVehicle)
            {
                return;
            }

            if (!_started || _timedVehicle != vehicle)
            {
                _timedVehicle  = vehicle;
                _started       = true;
                currentLapTime = 0f;
                return;
            }

            if (currentLapTime < 5f)
            {
                return;
            }

            if (currentLapTime < bestLapTime)
            {
                bestLapTime = currentLapTime;
            }

            previousLapTime = currentLapTime;
            currentLapTime  = 0f;
        }
    }
}
