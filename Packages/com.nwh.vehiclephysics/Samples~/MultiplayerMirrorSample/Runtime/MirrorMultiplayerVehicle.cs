// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#if MIRROR

#region

using Mirror;
using NWH.VehiclePhysics2.Input;
using UnityEngine;

#endregion

namespace NWH.VehiclePhysics2.Multiplayer
{
    /// <summary>
    /// Synchronizes vehicle state (inputs, lights, engine RPM) over Mirror networking.
    /// </summary>
    /// <remarks>
    /// This script does not synchronize physics (position/rotation/velocity).
    /// Add one of the following components to synchronize physics:
    /// - Mirror.NetworkTransformReliable (for position/rotation)
    /// - Mirror.NetworkRigidbodyReliable (for full physics sync)
    ///
    /// Works in both dedicated server and host+client modes.
    /// </remarks>
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(VehicleController))]
    public class MirrorMultiplayerVehicle : NetworkBehaviour
    {
        private const float SYNC_INTERVAL = 0.05f;  // Max 20 Hz

        // VehicleInputStates.shiftInto sentinels. TransmissionComponent treats anything above
        // NO_SHIFT_THRESHOLD as a live gear request.
        private const int NO_SHIFT           = VehicleInputStates.NO_SHIFT;
        private const int NO_SHIFT_THRESHOLD = VehicleInputStates.NO_SHIFT_THRESHOLD;

        private NetworkIdentity   _networkIdentity;
        private VehicleController _vehicleController;
        private bool              _vehicleInitialized;

        private float _nextSyncTime;


        private void Awake()
        {
            _networkIdentity   = GetComponent<NetworkIdentity>();
            _vehicleController = GetComponent<VehicleController>();
            _vehicleController.onVehicleInitialized.AddListener(OnVehicleInitialized);
        }


        private void OnVehicleInitialized()
        {
            _vehicleInitialized = true;
            ApplyOwnershipState();
        }


        public override void OnStartAuthority()
        {
            ApplyOwnershipState();
        }


        public override void OnStopAuthority()
        {
            ApplyOwnershipState();
        }


        private void ApplyOwnershipState()
        {
            if (!_vehicleInitialized)
            {
                return;
            }

            _vehicleController.SetMultiplayerMode(!_networkIdentity.isOwned);
            _nextSyncTime = 0f;
        }


        private void FixedUpdate()
        {
            if (!_vehicleInitialized || !_networkIdentity.isOwned)
            {
                return;
            }

            if (Time.time < _nextSyncTime)
            {
                return;
            }

            _nextSyncTime = Time.time + SYNC_INTERVAL;
            VehicleController.MultiplayerState currentState = _vehicleController.GetMultiplayerState();
            if (!SanitizeState(ref currentState))
            {
                return;
            }

            if (isServer)
            {
                RpcMultiplayerState(currentState);
            }
            else
            {
                CmdMultiplayerState(currentState);
            }
        }


        [Command]
        private void CmdMultiplayerState(VehicleController.MultiplayerState value)
        {
            if (!_vehicleInitialized)
            {
                return;
            }

            if (!SanitizeState(ref value))
            {
                return;
            }

            RpcMultiplayerState(value);
        }


        private static bool SanitizeState(ref VehicleController.MultiplayerState value)
        {
            // Mathf.Clamp passes NaN/Infinity through, so reject the whole snapshot first.
            if (!IsFinite(value.steering) || !IsFinite(value.throttle) || !IsFinite(value.brakes) ||
                !IsFinite(value.clutch) || !IsFinite(value.handbrake) ||
                !IsFinite(value.engineAngularVelocity))
            {
                return false;
            }

            value.steering = Mathf.Clamp(value.steering, -1f, 1f);
            value.throttle = Mathf.Clamp01(value.throttle);
            value.brakes = Mathf.Clamp01(value.brakes);
            value.clutch = Mathf.Clamp01(value.clutch);
            value.handbrake = Mathf.Clamp01(value.handbrake);
            // Normalise the no-shift sentinel; clamping it lands on -1 and commands reverse.
            // Live gear requests pass through - TransmissionComponent.ShiftInto bounds-checks
            // them against gears.Count itself.
            if (value.shiftInto <= NO_SHIFT_THRESHOLD)
            {
                value.shiftInto = NO_SHIFT;
            }
            return true;
        }


        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }


        [ClientRpc]
        private void RpcMultiplayerState(VehicleController.MultiplayerState value)
        {
            if (_vehicleInitialized && !_networkIdentity.isOwned)
            {
                _vehicleController.SetMultiplayerState(value);
            }
        }


        private void OnDestroy()
        {
            if (_vehicleController != null)
            {
                _vehicleController.onVehicleInitialized.RemoveListener(OnVehicleInitialized);
            }
        }
    }
}
#endif
