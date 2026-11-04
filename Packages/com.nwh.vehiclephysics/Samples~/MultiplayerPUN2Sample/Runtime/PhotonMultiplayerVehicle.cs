// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#if PUN_2_OR_NEWER

#region

using Photon.Pun;
using NWH.VehiclePhysics2.Input;
using UnityEngine;
using static NWH.VehiclePhysics2.VehicleController;

#endregion

namespace NWH.VehiclePhysics2.Multiplayer
{
    /// <summary>
    /// Networks vehicles through Photon Unity Networking 2.
    /// Supports dedicated server and host+client modes.
    /// The PhotonView owner simulates physics.
    /// </summary>
    [RequireComponent(typeof(PhotonView))]
    [RequireComponent(typeof(PhotonRigidbodyView))]
    [RequireComponent(typeof(PhotonTransformView))]
    [RequireComponent(typeof(VehicleController))]
    public class PhotonMultiplayerVehicle : MonoBehaviour, IPunObservable
    {
        // VehicleInputStates.shiftInto sentinels. TransmissionComponent treats anything above
        // NO_SHIFT_THRESHOLD as a live gear request.
        private const int NO_SHIFT           = VehicleInputStates.NO_SHIFT;
        private const int NO_SHIFT_THRESHOLD = VehicleInputStates.NO_SHIFT_THRESHOLD;
        private const int LEGACY_PAYLOAD_VERSION = 1;
        private const int PAYLOAD_VERSION        = 2;

        [System.Obsolete("Configure PhotonNetwork.SendRate once in the application's networking bootstrap. This field is retained only for serialized/source compatibility.")]
        [Min(1)]
        public int sendRate = 12;

        [System.Obsolete("Configure PhotonNetwork.SerializationRate once in the application's networking bootstrap. This field is retained only for serialized/source compatibility.")]
        [Min(1)]
        public int serializationRate = 12;

        private MultiplayerState  _mpState;
        private PhotonView        _photonView;
        private VehicleController _vehicleController;
        private bool              _canUseExtendedPayload;
        private bool              _vehicleInitialized;


        public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
        {
            if (!_vehicleInitialized)
            {
                return;
            }

            if (stream.IsWriting)
            {
                _mpState = _vehicleController.GetMultiplayerState();

                // Input
                stream.SendNext(_mpState.lightState);
                stream.SendNext(_mpState.engineAngularVelocity);

                stream.SendNext(_mpState.steering);
                stream.SendNext(_mpState.throttle);
                stream.SendNext(_mpState.clutch);
                stream.SendNext(_mpState.handbrake);
                stream.SendNext(_mpState.shiftInto);
                stream.SendNext(_mpState.shiftUp);
                stream.SendNext(_mpState.shiftDown);
                stream.SendNext(_mpState.trailerAttachDetach);
                stream.SendNext(_mpState.horn);
                stream.SendNext(_mpState.engineStartStop);
                stream.SendNext(_mpState.cruiseControl);
                stream.SendNext(_mpState.boost);
                stream.SendNext(_mpState.flipOver);
                // Keep new payload fields at the end so prior field positions remain stable.
                if (_canUseExtendedPayload)
                {
                    stream.SendNext(_mpState.brakes);
                    stream.SendNext(PAYLOAD_VERSION);
                }
            }
            else
            {
                try
                {
                    MultiplayerState incomingState = default;

                    // Input
                    incomingState.lightState            = (int)stream.ReceiveNext();
                    incomingState.engineAngularVelocity = (float)stream.ReceiveNext();

                    incomingState.steering            = (float)stream.ReceiveNext();
                    incomingState.throttle            = (float)stream.ReceiveNext();
                    incomingState.clutch              = (float)stream.ReceiveNext();
                    incomingState.handbrake           = (float)stream.ReceiveNext();
                    incomingState.shiftInto           = (int)stream.ReceiveNext();
                    incomingState.shiftUp             = (bool)stream.ReceiveNext();
                    incomingState.shiftDown           = (bool)stream.ReceiveNext();
                    incomingState.trailerAttachDetach = (bool)stream.ReceiveNext();
                    incomingState.horn                = (bool)stream.ReceiveNext();
                    incomingState.engineStartStop     = (bool)stream.ReceiveNext();
                    incomingState.cruiseControl       = (bool)stream.ReceiveNext();
                    incomingState.boost               = (bool)stream.ReceiveNext();
                    incomingState.flipOver            = (bool)stream.ReceiveNext();

                    int payloadVersion = LEGACY_PAYLOAD_VERSION;
                    if (_canUseExtendedPayload)
                    {
                        // beta2 sent only the 15-field prefix; 14.2.1 appended brakes without a
                        // version. Missing optional values intentionally retain these defaults.
                        if (TryReceiveNext(stream, out float receivedBrakes))
                        {
                            incomingState.brakes = receivedBrakes;
                        }

                        if (TryReceiveNext(stream, out int receivedPayloadVersion))
                        {
                            payloadVersion = receivedPayloadVersion;
                        }
                    }

                    if (payloadVersion < LEGACY_PAYLOAD_VERSION)
                    {
                        return;
                    }

                    // Validate received values. Mathf.Clamp passes NaN through, so reject the whole
                    // snapshot and keep the last valid one rather than feeding it to the vehicle.
                    if (!IsFinite(incomingState.engineAngularVelocity) || !IsFinite(incomingState.steering) ||
                        !IsFinite(incomingState.throttle) || !IsFinite(incomingState.brakes) ||
                        !IsFinite(incomingState.clutch) || !IsFinite(incomingState.handbrake))
                    {
                        return;
                    }

                    incomingState.steering = Mathf.Clamp(incomingState.steering, -1f, 1f);
                    incomingState.throttle = Mathf.Clamp01(incomingState.throttle);
                    incomingState.brakes = Mathf.Clamp01(incomingState.brakes);
                    incomingState.clutch = Mathf.Clamp01(incomingState.clutch);
                    incomingState.handbrake = Mathf.Clamp01(incomingState.handbrake);
                    // Normalise the no-shift sentinel; clamping it lands on -1 and commands reverse.
                    // Live gear requests pass through - TransmissionComponent.ShiftInto bounds-checks
                    // them against gears.Count itself.
                    if (incomingState.shiftInto <= NO_SHIFT_THRESHOLD)
                    {
                        incomingState.shiftInto = NO_SHIFT;
                    }

                    _mpState = incomingState;
                    _vehicleController.SetMultiplayerState(_mpState);
                }
                catch (System.InvalidCastException e)
                {
                    Debug.LogError($"PhotonMultiplayerVehicle: Failed to deserialize state: {e.Message}");
                }
                catch (System.IndexOutOfRangeException e)
                {
                    Debug.LogError($"PhotonMultiplayerVehicle: Received an incomplete legacy state: {e.Message}");
                }
            }
        }


        private static bool TryReceiveNext<T>(PhotonStream stream, out T value)
        {
            value = default;

            try
            {
                object received = stream.ReceiveNext();
                if (received is T typedValue)
                {
                    value = typedValue;
                    return true;
                }
            }
            catch (System.IndexOutOfRangeException)
            {
                // Optional suffix not present (beta2 or 14.2.1 sender).
            }

            return false;
        }


        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }


        private void Awake()
        {
            _photonView        = GetComponent<PhotonView>();
            _vehicleController = GetComponent<VehicleController>();
            if (_vehicleController != null)
            {
                _vehicleController.onVehicleInitialized.AddListener(Initialize);
            }
        }


        private void Initialize()
        {
            int observedIndex = _photonView.ObservedComponents.IndexOf(this);
            _canUseExtendedPayload = observedIndex >= 0 && observedIndex == _photonView.ObservedComponents.Count - 1;
            if (!_canUseExtendedPayload)
            {
                Debug.LogWarning(
                    "PhotonMultiplayerVehicle must be the final PhotonView Observed Component to use the " +
                    "versioned service-brake payload. Falling back to the beta2 15-field payload.",
                    this);
            }

            _vehicleInitialized = true;
            ApplyOwnershipState();
        }


        private void LateUpdate()
        {
            if (!_vehicleInitialized)
            {
                return;
            }

            // Polling retains support for PUN2 versions before 2.22, where
            // IOnPhotonViewControllerChange did not exist, and applies a transfer on the first
            // frame after Photon updates IsMine.
            if (_vehicleController.MultiplayerIsRemote == _photonView.IsMine)
            {
                ApplyOwnershipState();
            }
        }


        private void ApplyOwnershipState()
        {
            if (_vehicleInitialized)
            {
                _vehicleController.SetMultiplayerMode(!_photonView.IsMine);
            }
        }


        private void OnDestroy()
        {
            if (_vehicleController != null)
            {
                _vehicleController.onVehicleInitialized.RemoveListener(Initialize);
            }
        }
    }
}
#endif
