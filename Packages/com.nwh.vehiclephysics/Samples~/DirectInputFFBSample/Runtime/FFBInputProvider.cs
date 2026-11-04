#if NWH_DIRECTINPUT

using NWH.Common.SceneManagement;
using NWH.Common.Vehicles;
using NWH.VehiclePhysics2.Powertrain.Wheel;
using NWH.WheelController3D;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_EDITOR
using NWH.NUI;
using UnityEditor;
#endif

namespace NWH.VehiclePhysics2.Input
{
    [DefaultExecutionOrder(+150)]
    public class FFBInputProvider : VehicleInputProviderBase
    {
        [UnityEngine.Tooltip("Should all steering filtering and smoothing be ignored?")]
        public bool useDirectInput = true;

        [Tooltip("Maximum torque output of your steering wheel in Nm. Used to scale physics forces appropriately.\n\nExamples:\n- Logitech G29/G923: 2-3 Nm\n- Thrustmaster T300: 4-5 Nm\n- Fanatec CSL DD: 5-8 Nm\n- Moza R9: 9 Nm\n- Fanatec DD1/DD2: 15-20 Nm\n- Simagic Alpha: 15-18 Nm\n- Simucube 2 Pro: 25 Nm\n\nSet this to match your wheel's peak torque for accurate force scaling.")]
        [Range(1f, 32f)]
        public float wheelbaseTorque = 8f;

        [UnityEngine.Tooltip("Number by which the input steering value received from the wheel is multiplied.")]
        public float steeringSensitivity = 1f;

        [UnityEngine.Tooltip("If enabled gears 3 and 4 will be used for D/N/R shifting. Requires Automatic Transmission Reverse Type " +
            "to be set to 'Require Shift Input' and Transmission Type to 'Automatic' or 'Automatic Sequential'.")]
        public bool hShifterUse34asDR = false;

        [UnityEngine.Tooltip("Target VehicleController.")]
        public VehicleController vehicleController;

        [UnityEngine.Tooltip("Multiplier by which the overall force is multiplied. Set to 0 to disable force feedback.")]
        public float overallEffectStrength = 1f;

        [UnityEngine.Tooltip("Multiplier by which the collision force is multiplied.")]
        public float collisionEffectMultiplier = 1f;

        [Tooltip("Impact speed change in m/s that produces a full-scale collision jolt.")]
        [Range(1f, 20f)]
        public float collisionFullScaleDeltaV = 5f;

        [Tooltip("Flips the sign of the force sent to the device. Set this if steering right pushes the wheel further right instead of back toward centre.")]
        public bool invertFFBOutput = false;

        [Tooltip("Strength of the end stop felt past full steering lock, as a fraction of full device torque.")]
        [Range(0f, 1f)]
        public float softLockStrength = 1f;

        [Tooltip("Degrees of physical wheel travel past lock over which the end stop ramps to full strength.")]
        [Range(1f, 30f)]
        public float softLockRampDeg = 6f;


        [Tooltip("Wheelbase steering rotation limit")]
        public float deviceRotationRange = 900f; // Physical wheel's max rotation


        [UnityEngine.Tooltip(
            "The curve that dictates how much of FFB force (Y-Axis) applies per steering ratio (X-Axis) to alleviate the oscillation effect, must overlap with the curve below! - the values must be 0 to 1")]
        public AnimationCurve forceFeedbackEffect;
        [UnityEngine.Tooltip(
            "The curve that dictates how much centering force (Y-Axis) applies per steering ratio (X-Axis) to alleviate the lack of FFB feeling, must overlap with the curve above! - the values must be 0 to 1")]
        public AnimationCurve springEffect;

        [UnityEngine.Tooltip("How hard to steer when vehicle is stationary or near stationary.")]
        public float lowSpeedFriction = 8f;

        [UnityEngine.Tooltip("How hard to steer when vehicle is moving. Big values may dampen the steering, and small values can do so if the wheelbase is too strong!")]
        public float friction = 2f;

        [UnityEngine.Tooltip("Strength of centering force (the tendency of the steering wheel to center itself) when suspension is compressed.\r\nAlso affects the feel of bumps as the steering center moves based on suspension compression (e.g. when\r\nright wheel goes over a bump on the road the steering wheel center moves to the left).")]
        public float centeringForceStrength = 5;

        [Range(0, 1), UnityEngine.Tooltip("Related to the angle of centering force, it offsets the center. So if the car is drifting at some degrees, the \"center\" is not zero but the drifting angle.")]
        public float centeringForceOffset = 0.4f;


        [UnityEngine.Tooltip("Strength of spring force (forcing the steering wheel to center itself) when in deadzone")]
        public float springEffectStrength = 0f;

        [Range(0, 1), UnityEngine.Tooltip("Coefficient of the DirectInput friction (dry-clutch) effect - a small constant resistance so the wheel never feels freewheeling. Fades as the tires slide (slip factor) and is divided by wheelbase torque, so the delivered effect is mild. The velocity damper does the main stabilising.")]
        public float frictionCoeffAmount = 0.25f;


        [Tooltip("Caster angle in degrees. Drives the kingpin jacking term, which turns vertical load into steering weight - so the wheel keeps effort in a slide while the tire model's pneumatic trail still provides the grip-limit lightening. Typical: 3-7 road cars, 5-8 rally. FFBVehicleSettings.casterAngle > 0 overrides per car.")]
        [Range(0f, 15f)]
        public float casterAngle = 7f;

        [Tooltip("Lateral kingpin-to-contact-patch offset in metres. Converts vertical load into steering weight, so the wheel keeps effort in a slide and lightens over a crest.")]
        [Range(0f, 0.15f)]
        public float kingpinOffset = 0.05f;

        [Tooltip("Strength of suspension bump feedback. Feel curbs, potholes, and road texture through steering.")]
        [Range(0f, 2f)]
        public float suspensionBumpStrength = 1.2f;

        [Tooltip("Minimum suspension velocity (m/s) to trigger bump feedback. Lower = more sensitive to small bumps.")]
        [Range(0.1f, 2f)]
        public float suspensionBumpThreshold = 0.3f;





        // ─────────────────────────────────────────────────────────────
        // FFB: high-rate output, mixing, damping, texture
        // ─────────────────────────────────────────────────────────────

        [Tooltip("Output rate of the dedicated force feedback thread in Hz. 333 Hz covers the 40-150 Hz band where kerb, rut and grip-limit detail live.")]
        [Range(120f, 500f)]
        public float ffbThreadHz = 333f;


        [Tooltip("Maximum combined texture (road/scrub/kerb/engine/ABS) as a fraction of full force, before mixing with the self-aligning torque. Keeps the SAT dominant while letting detail survive at the grip limit.")]
        [Range(0f, 1f)]
        public float textureBudget = 0.45f;

        [Tooltip("Soft-clip knee: force is linear (full strength) up to this fraction, then compresses smoothly toward maximum instead of hard-clipping. 1 = hard clip.")]
        [Range(0.5f, 1f)]
        public float softClipKnee = 0.8f;

        [Tooltip("Maximum rate of change of output torque in Nm/s. Bounds impact spikes a real steering rack could not produce. 0 = unlimited.")]
        [Range(0f, 1000f)]
        public float maxSlewNmPerSec = 200f;

        [Tooltip("Velocity damper strength. Stabilises the wheel (strongest at low speed) and replaces low-speed signal attenuation, so the self-aligning torque stays at full strength everywhere.")]
        [Range(0f, 1f)]
        public float damperStrength = 0.12f;

        [Tooltip("Vehicle speed (m/s) at which the damper reaches its high-speed floor.")]
        [Range(0.5f, 10f)]
        public float damperFadeSpeed = 3f;

        [Tooltip("Damper strength multiplier at and above the fade speed. This is the steering 'drag' felt at speed - too low and a direct-drive wheel feels freewheeling, too high and road detail smears.")]
        [Range(0f, 1f)]
        public float damperHighSpeedFloor = 0.3f;

        [Tooltip("Strength of the legacy suspension-difference centering offset. 0 = off (recommended for direct drive; centering comes from the physics mechanical trail).")]
        [Range(0f, 2f)]
        public float suspensionCenteringStrength = 0f;

        [Tooltip("Strength of road texture derived from sub-frame tire-force variation. 0 = off.")]
        [Range(0f, 1f)]
        public float roadTextureStrength = 0.35f;









        // Kept serialized and public so projects compiled or authored against the v14 beta API
        // continue to load. The high-rate rack-force implementation intentionally does not use
        // these frame-rate-dependent oscillator/filter controls.
        #region Deprecated v14 beta compatibility fields
        [Obsolete("Collision feedback now scales from collisionFullScaleDeltaV; this field is retained for serialization compatibility.")]
        [HideInInspector] public float collisionWaitDuration = 0.24f;
        [Obsolete("Frame-rate output smoothing was replaced by the high-rate output thread and slew limit.")]
        [HideInInspector] public float smoothing = 0f;
        [Obsolete("The legacy steering-angle FFB dead zone was removed. Use steeringDeadzone for input noise.")]
        [HideInInspector] public float deadZoneDeg = 1.5f;
        [Obsolete("Use springEffectStrength or suspensionCenteringStrength.")]
        [HideInInspector] public float trueCenterSpringStrength = 0f;
        [Obsolete("Minimum-force injection was removed because it masks tire detail.")]
        [HideInInspector] public float minimumFFBamount = 0f;
        [Obsolete("Longitudinal steering feel is now controlled by longitudinalCoeff and scrubRadius.")]
        [HideInInspector] public float longitudinalWeightTransferStrength = 0.6f;
        [Obsolete("The fixed-frequency engine oscillator was removed; roadTextureStrength uses measured rack force.")]
        [HideInInspector] public float engineResonanceStrength = 0.1f;
        [Obsolete("The fixed-frequency engine oscillator was removed.")]
        [HideInInspector] public float engineResonanceRpmFalloff = 0.5f;
        [Obsolete("The fixed-frequency engine oscillator was removed.")]
        [HideInInspector] public float engineResonanceSpeedFalloff = 15f;
        [Obsolete("Frame reconstruction was replaced by the dedicated high-rate output thread.")]
        [HideInInspector] public float maxExtrapolation = 1f;
        [Obsolete("The frame-rate output filter was replaced by high-rate output and maxSlewNmPerSec.")]
        [HideInInspector] public float ffbOutputCutoffHz = 0f;
        [Obsolete("The fixed-frequency scrub oscillator was removed; use roadTextureStrength.")]
        [HideInInspector] public float scrubFrequency = 20f;
        [Obsolete("The fixed-frequency ABS oscillator was removed; use roadTextureStrength.")]
        [HideInInspector] public float absPulseStrength = 0f;
        [Obsolete("The fixed-frequency ABS oscillator was removed.")]
        [HideInInspector] public float absPulseHz = 18f;
        [Obsolete("The fixed-frequency kerb oscillator was removed; use roadTextureStrength and suspensionBumpStrength.")]
        [HideInInspector] public float kerbStrength = 0.5f;
        [Obsolete("The fixed-frequency kerb oscillator was removed.")]
        [HideInInspector] public float kerbHz = 55f;
        [Obsolete("Kerb response is now derived from rack force and suspensionBumpThreshold.")]
        [HideInInspector] public float kerbVelThreshold = 0.8f;
        [Obsolete("The synthetic shift jolt was removed.")]
        [HideInInspector] public float shiftJoltStrength = 0f;
        [Obsolete("The synthetic shift jolt was removed.")]
        [HideInInspector] public float shiftJoltDuration = 0.06f;
        [Obsolete("DirectInput mappings are normalized to 0..1; this legacy flag was never read.")]
        [HideInInspector] public bool throttleZeroToOne = true;
        [Obsolete("DirectInput mappings are normalized to 0..1; this legacy flag was never read.")]
        [HideInInspector] public bool brakeZeroToOne = true;
        [Obsolete("DirectInput mappings are normalized to 0..1; this legacy flag was never read.")]
        [HideInInspector] public bool clutchZeroToOne = true;
        [Obsolete("DirectInput mappings are normalized to 0..1; this legacy flag was never read.")]
        [HideInInspector] public bool handbrakeZeroToOne = true;
        #endregion

        [UnityEngine.Tooltip("Flips the sign on the steering input.")]
        public bool flipSteeringInput = false;

        [UnityEngine.Tooltip("Flips the sign on the throttle input.")]
        public bool flipThrottleInput = true;

        [UnityEngine.Tooltip("Flips the sign on the brake input.")]
        public bool flipBrakeInput = true;

        [UnityEngine.Tooltip("Flips the sign on the clutch input.")]
        public bool flipClutchInput = true;

        [UnityEngine.Tooltip("Flips the sign on the handbrake input.")]
        public bool flipHandbrakeInput = true;

        [UnityEngine.Tooltip("Determines which wheelbase axis will be used for steering. Normally for wheel base devices it is the capital X axis and is from 0 to 1")]
        public string steeringAxis = "X";

        [UnityEngine.Tooltip("Normally for wheel base devices the steering axis is from 0 to 1 but if it is from -1 to 1 then uncheck this checkmark")]
        public bool steeringAxis0to1 = true;

        [UnityEngine.Tooltip("Determines which d-input device will be used for throttle.\r\nIf there is no d-input axis, the button mapping from Vehicle Input Provider can be used instead.")]
        public string throttleAxis = "throttle";


        [UnityEngine.Tooltip("Determines which d-input device will be used for braking.\r\nIf there is no d-input axis, the button mapping from Vehicle Input Provider can be used instead.")]
        public string brakeAxis = "brake";


        [UnityEngine.Tooltip("Determines which d-input device will be used for clutch.\r\nIf there is no d-input axis, the button mapping from Vehicle Input Provider can be used instead.")]
        public string clutchAxis = "clutch";


        [UnityEngine.Tooltip("Determines which d-input device be used for steering.\r\nIf there is no d-input axis, the button mapping from Vehicle Input Provider can be used instead.")]
        public string handbrakeAxis = "";


        [UnityEngine.Tooltip("Primary D-Input shift up button.")]
        public string shiftUpButton = "shiftUpButton";

        [UnityEngine.Tooltip("Primary D-Input shift down button.")]
        public string shiftDownButton = "shiftDownButton";

        [UnityEngine.Tooltip("Alternative D-Input shift up button.\r\nTo be used when there is both a sequential stick shifter and paddles.")]
        public string altShiftUpButton = "altShiftUpButton";

        [UnityEngine.Tooltip("Alternative D-Input shift down button.\r\nTo be used when there is both a sequential stick shifter and paddles.")]
        public string altShiftDownButton = "altShiftDownButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into reverse gear.")]
        public string shiftIntoReverseButton = "shiftIntoReverseButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into neutral gear.")]
        public string shiftIntoNeutralButton = "shiftIntoNeutralButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 1st gear.")]
        public string shiftInto1stButton = "shiftInto1stButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 2nd gear.")]
        public string shiftInto2ndButton = "shiftInto2ndButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 3rd gear.")]
        public string shiftInto3rdButton = "shiftInto3rdButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 4th gear.")]
        public string shiftInto4thButton = "shiftInto4thButton";
        [UnityEngine.Tooltip("D-Input Button used to shift into 5th gear.")]
        public string shiftInto5thButton = "shiftInto5thButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 6th gear.")]
        public string shiftInto6thButton = "shiftInto6thButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 7th gear.")]
        public string shiftInto7thButton = "shiftInto7thButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 8th gear.")]
        public string shiftInto8thButton = "shiftInto8thButton";

        [UnityEngine.Tooltip("D-Input Button used to shift into 9th gear.")]
        public string shiftInto9thButton = "shiftInto9thButton";

        [UnityEngine.Tooltip("D-Input Button used to trigger handbrake.\r\nFor analog input use handbrakeAxis mapping instead.")]
        public string handbrakeButton = "handbrakeButton";

        public float throttleDeadzone = 0.02f;
        public float brakeDeadzone = 0.02f;
        public float clutchDeadzone = 0.02f;
        public float handbrakeDeadzone = 0.02f;
        public float steeringDeadzone = 0.00f;


        // Universal D-Input plugin values
        private const float DI_MAX_FORCE = 10000f;
        private const float DI_MIN_FORCE = -10000f;

        // Inputs
        [SerializeField][Range(-1, 1)] private float _steeringInput;
        [SerializeField][Range(0, 1)] private float _throttleInput;
        [SerializeField][Range(0, 1)] private float _brakeInput;
        [SerializeField][Range(0, 1)] private float _clutchInput;
        [SerializeField][Range(0, 1)] private float _handbrakeInput = 0;
        [SerializeField] private int _shiftIntoInput = VehicleInputStates.NO_SHIFT;
        [SerializeField] private bool _shiftUpInput = false;
        [SerializeField] private bool _shiftDownInput = false;

        // Forces
        [SerializeField][Range(-100000, 100000)] private float _totalForce = 0;
        [SerializeField][Range(-100000, 100000)] private float _springForce = 0;
        [SerializeField][Range(-100000, 100000)] private float _combinedFriction;
        [SerializeField][Range(-100000, 100000)] private float _centeringForce;
        [SerializeField][Range(0, 100)] private float _primaryForcePct = 0;
        [SerializeField][Range(0, 100)] private float _effectsForcePct = 0;
        [SerializeField][Range(0, 100)] private float _totalForcePct = 0;

        // How much the soft clip is compressing. Not overflow past full scale: soft clipping
        // holds that at zero.
        [SerializeField][Range(0, 100)] private float _compressionPct = 0;

        // Signed column torque in Nm for checking output polarity.
        [SerializeField] private float _signedSatNm = 0;

        private float _centerPosition;
        private FFBVehicleSettings _ffbSettings;
        private WheelController _leftWC;
        private WheelController _rightWC;
        private bool _ffbMissingWarned;

        // Vehicle-specific coefficients
        private float _overallCoeff = 1f;
        private float _lowSpeedFrictionCoeff = 1f;
        private float _frictionCoeff = 1f;
        private float _centeringCoeff = 1f;
        private float _wheelRotationRange = 540f;

        // Advanced physics coefficients
        private float _longitudinalCoeff = 0.5f;
        private float _scrubRadius = 0.02f;

        // Suspension effect coefficients
        private float _suspensionBumpStrength = 1.2f;
        private float _suspensionBumpThreshold = 0.3f;


        // Measured static front axle load; normalizes the rack load modulation.
        private float _staticFrontLoad;
        private float _kingpinOffset = 0.05f;




        // One rack-torque sample per wheel substep, timestamped off _clock.
        private struct RackSample
        {
            public double t;
            public float torque;
        }

        private const int RING_SIZE = 32;
        private const float TEXTURE_HIGHPASS_CUTOFF_HZ = 8f;
        private readonly RackSample[] _rackRing = new RackSample[RING_SIZE];
        private int _rackWrite;

        // Monotonic clock shared with the FFB thread - Time.* is main-thread only.
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

        // Everything the FFB thread needs that can only be read on the main thread.
        private struct FfbSnapshot
        {
            public double publishTime;
            public bool active;
            public float masterGain;
            public float gainN;
            public float centeringTorque;
            public float steerCurveMul;
            public float texGain;
            public float textureBudget;
            public float softClipKnee;
            public float slewNPerSec;
            public float wheelbaseTorque;
            public float suspensionBumpN;
            public float endStopN;
            public float collisionN;
            public bool invertOutput;
        }

        private readonly FfbSnapshot[] _snapshots = new FfbSnapshot[2];
        private int _snapshotIndex;

        // FFB output thread
        private System.Threading.Thread _ffbThread;
        private volatile bool _ffbThreadStop;
        private bool _ffbThreadStopWarningIssued;
        private volatile string _ffbDeviceSerial;
        private string _ffbWriterSerial;
        private DirectInputManager.DIManager.ExternalFfbWriterLease _ffbWriterLease;
        private volatile bool _constantForceReady;
        private volatile int _threadTotalForce;
        private volatile float _threadSatN;
        private volatile float _threadTextureN;
        private volatile float _threadCompression;
        private volatile float _threadSatNm;
        private float _threadPrevDriveN;
        private float _threadTexLowpass;

        // Per-substep subscription (fed by WheelControllerGroup.OnSubstepComplete)
        private WheelControllerGroup _subscribedGroup;
        private float _satSubstepLast;
        private int _rackWriteSeenAtFixedUpdate;

        // useRawInput belongs to the vehicle. The provider temporarily overrides it while it owns
        // that vehicle, then restores the authored/runtime value on every release path.
        private VehicleController _rawInputVehicle;
        private bool _rawInputValueBeforeOverride;
        private bool _rawInputOverrideApplied;



        //

        private Dictionary<string, bool> _lastFrameButtonStates = new();

        private float _collisionN;
        private double _collisionDecayFrom;

        // Normalized overshoot past the car's steering lock, measured before the input clamp.
        private float _lockOvershoot;

        public override void Awake()
        {
            base.Awake();
            Vehicle.onActiveVehicleChanged.AddListener(HandleActiveVehicleChange);
        }

        private void OnEnable()
        {
            InputSystem.onDeviceChange -= HandleInputSystemDeviceChange;
            InputSystem.onDeviceChange += HandleInputSystemDeviceChange;
        }

        void Start()
        {
            if (DIInputManager.Instance == null)
            {
                Destroy(this.gameObject);
                Debug.LogException(new Exception("Direct Input Manager Not Found!"));
                return;
            }

            if (vehicleController == null)
            {
                vehicleController = Vehicle.ActiveVehicle as VehicleController;
            }

            PrepareVehicle();

            // Startup doesn't go through HandleActiveVehicleChange, so hook the initial vehicle here.
            // Remove-before-add to stay idempotent.
            if (vehicleController != null)
            {
                vehicleController.onCollision.RemoveListener(HandleCollision);
                vehicleController.onCollision.AddListener(HandleCollision);
            }
        }

        private void Update()
        {
            if (vehicleController == null || !vehicleController.isActiveAndEnabled || !vehicleController.isPlayerControllable)
            {
                RestoreRawInputOverride();
                ZeroAllInputs();
                ZeroAllForces();
                return;
            }

            if (_leftWC == null || _rightWC == null)
            {
                ZeroAllInputs();
                ZeroAllForces();
                return;
            }

            // Update() keeps running at timeScale 0 while FixedUpdate stops, which would re-push
            // a frozen snapshot.
            if (Time.timeScale < 0.01f)
            {
                ZeroAllInputs();
                ZeroAllForces();
                return;
            }

            GetWheelInputs();
            SetVehicleInputs();

            // Mirrored for the inspector only - the thread writes the device itself.
            int threadForce = _threadTotalForce;
            _totalForce = threadForce;
            _totalForcePct = Mathf.Abs(_totalForce) / DI_MAX_FORCE * 100f;
            _primaryForcePct = Mathf.Abs(_threadSatN) * 100f;
            _effectsForcePct = Mathf.Abs(_threadTextureN) * 100f;
            _compressionPct = _threadCompression;
            _signedSatNm = _threadSatNm;
        }

        void FixedUpdate()
        {
            if (vehicleController == null)
            {
                RestoreRawInputOverride();
                // Persistent rig idles through menu scenes with no active vehicle - normal, not an
                // error. Logging here would flood the console at the physics-tick rate.
                ZeroAllForces();
                return;
            }
            if (!vehicleController.isActiveAndEnabled || !vehicleController.isPlayerControllable)
            {
                RestoreRawInputOverride();
                ZeroAllForces();
                return;
            }

            DIInputManager inputManager = DIInputManager.Instance;
            DirectInputDevice selectedFfbDevice = inputManager?.ffbDevice;
            if (selectedFfbDevice == null ||
                !selectedFfbDevice.added ||
                !selectedFfbDevice.enabled ||
                string.IsNullOrEmpty(selectedFfbDevice.description.serial))
            {
                RestoreRawInputOverride();
                ReleaseFfbWriterForMissingDevice();
                if (!_ffbMissingWarned)
                {
                    Debug.LogWarning("Unity Direct Input manager or an FFB-Capable device not found!");
                    _ffbMissingWarned = true;
                }
                ZeroAllForces();
                return;
            }
            _ffbMissingWarned = false;

            if (!vehicleController.enabled)
            {
                ZeroAllForces();
                return;
            }

            if (_leftWC == null || _rightWC == null)
            {
                RestoreRawInputOverride();
                return;
            }

            string deviceSerial = selectedFfbDevice.description.serial;
            if (!EnsureFfbWriterOwnership(deviceSerial))
            {
                ZeroAllForces();
                return;
            }

            _ffbDeviceSerial = deviceSerial;
            // The output thread is the ONLY writer for constant force. Its manager lease prevents
            // StopAllFFBEffects/Destroy from racing a stalled native update during scene teardown.
            inputManager.ConstantForceEnabled = false;
            EnsureConstantForceEffect();
            inputManager.SpringForceEnabled = true;
            inputManager.SpringSaturation = (uint)DI_MAX_FORCE;
            inputManager.FrictionForceEnabled = true;
            inputManager.DamperForceEnabled = true;
            // This provider has no periodic-effect signal. Do not leave an unrelated manager sine
            // effect running outside the documented master gain.
            inputManager.SineForceEnabled = false;
            inputManager.SineMagnitude = 0;

            ApplyRawInputOverride();

            // Per-substep callback gives ~200Hz physics torque once the wheel group exists.
            SubscribeSubstep();

            // Suspension-difference centering, off by default; main centering is the Fy*tm trail in ComputeRackTorque.
            if (suspensionCenteringStrength > 0.001f)
            {
                float suspensionDiff = (_rightWC.spring.length / _rightWC.spring.maxLength) -
                                       (_leftWC.spring.length / _leftWC.spring.maxLength);
                float deadbandedDiff = Mathf.Abs(suspensionDiff) > 0.05f ? suspensionDiff : 0f;
                _centerPosition = deadbandedDiff * centeringForceOffset;
                _centeringForce = (_steeringInput - _centerPosition) * centeringForceStrength * _centeringCoeff * suspensionCenteringStrength;
            }
            else
            {
                _centerPosition = 0f;
                _centeringForce = 0f;
            }

            // Sleeping groups do not publish substeps. Add one main-thread sample whenever the
            // write index has not advanced since the previous FixedUpdate so steering changes and
            // the final relaxation to zero still reach the output thread.
            int rackWrite = System.Threading.Volatile.Read(ref _rackWrite);
            if (rackWrite == _rackWriteSeenAtFixedUpdate)
            {
                // A sleeping group retains its last tire SAT and scrub telemetry. Recompute only
                // the load/steer-angle jacking term in that state so stale cornering torque is not
                // held indefinitely while parking effort can still follow the steering angle.
                bool includeDynamicTireForces = _subscribedGroup == null || !_subscribedGroup.isAsleep;
                PushRackSample(ComputeRackTorque(includeDynamicTireForces));
            }
            _rackWriteSeenAtFixedUpdate = System.Threading.Volatile.Read(ref _rackWrite);

            StartFfbThread();

            PublishSnapshot(BuildSnapshot());

            // Velocity damper: strongest at low speed, fades with speed. Stays active through
            // impacts to keep the wheel damped after a hit.
            {
                float damperSpeed01 = Mathf.Clamp01(vehicleController.Speed / Mathf.Max(damperFadeSpeed, 0.01f));
                float damperScale = Mathf.Lerp(1f, damperHighSpeedFloor, damperSpeed01);
                float damperN = damperStrength * damperScale * overallEffectStrength * _overallCoeff;
                DIInputManager.Instance.DamperMagnitude = (int)Mathf.Clamp(damperN * DI_MAX_FORCE, 0f, DI_MAX_FORCE);
            }

            // Friction condition effect (off by default: frictionCoeffAmount = 0).
            _combinedFriction = Mathf.Lerp(lowSpeedFriction, friction, vehicleController.Speed - 0.2f) * _lowSpeedFrictionCoeff * _frictionCoeff;
            // Slip above 1 would otherwise drive the attenuation, and the device magnitude, negative.
            float leftSlipFactor = Mathf.Clamp01(1f - Mathf.Abs(_leftWC.frictionSlip.y));
            float rightSlipFactor = Mathf.Clamp01(1f - Mathf.Abs(_rightWC.frictionSlip.y));
            float slipFactor = Mathf.Min(leftSlipFactor, rightSlipFactor);
            _combinedFriction *= slipFactor;
            float masterGain = Mathf.Max(0f, overallEffectStrength * _overallCoeff);
            float frictionN = DI_MAX_FORCE * _combinedFriction * frictionCoeffAmount * masterGain /
                              Mathf.Max(wheelbaseTorque, 0.0001f);
            DIInputManager.Instance.FrictionMagnitude = (int)Mathf.Clamp(frictionN, 0f, DI_MAX_FORCE);

            // Spring (center deadzone) effect, off by default (springEffectStrength = 0).
            float springRatio01 = vehicleController.steering.maximumSteerAngle > 0.01f
                ? Mathf.Abs(vehicleController.steering.angle) / vehicleController.steering.maximumSteerAngle
                : 0f;
            float DISpring = Mathf.Lerp(0, DI_MAX_FORCE * springEffectStrength / wheelbaseTorque, vehicleController.Speed - 0.4f);
            DISpring = Mathf.Abs(DISpring) * Mathf.Clamp01(springEffect != null && springEffect.length > 0 ? springEffect.Evaluate(springRatio01) : 0f);
            DISpring *= overallEffectStrength * _overallCoeff;
            _springForce = DISpring;
            DIInputManager.Instance.SpringCoefficient = (int)Mathf.Clamp(_springForce, 0f, DI_MAX_FORCE);
        }

        /// <summary>
        /// τ = Mz(tire) + ΔFx × Rscrub + Fz × d_kingpin × sin(caster) × sin(steer), load-scaled.
        ///
        /// All trail lives in the tire model, so the pneumatic collapse past peak slip reaches the
        /// wheel intact - that collapse is the understeer cue. Non-collapsing weight comes from
        /// vertical load through kingpin/caster jacking, not from Fy, so it survives a slide and
        /// unloads over a crest. Scrub is differential (right minus left): kingpin geometry mirrors
        /// L/R, so symmetric long. forces cancel at the rack; only asymmetry (split-μ, kerb,
        /// single-wheel lock) reaches the wheel.
        /// </summary>
        private float ComputeRackTorque(bool includeDynamicTireForces = true)
        {
            float effectiveCasterAngle = casterAngle;
            if (_ffbSettings != null && _ffbSettings.casterAngle > 0f)
            {
                effectiveCasterAngle = _ffbSettings.casterAngle;
            }

            float satCoeff = _ffbSettings != null ? _ffbSettings.satCoefficient : 1f;
            bool singleSteeredWheel = _leftWC == _rightWC;

            float leftSAT = includeDynamicTireForces ? _leftWC.aligningMoment : 0f;
            float rightSAT = includeDynamicTireForces && !singleSteeredWheel ? _rightWC.aligningMoment : 0f;
            float scrubSAT = !includeDynamicTireForces || singleSteeredWheel
                ? 0f
                : (_rightWC.frictionForceMagnitude.x - _leftWC.frictionForceMagnitude.x)
                  * _scrubRadius * _longitudinalCoeff;

            // Caster/KPI jacking: load-derived steering weight.
            float mechanicalTrailCoeff = _ffbSettings != null ? _ffbSettings.mechanicalTrailCoeff : 0.2f;
            float frontLoad = singleSteeredWheel ? _leftWC.load : _leftWC.load + _rightWC.load;
            float jackTorque = frontLoad
                               * _kingpinOffset
                               * Mathf.Sin(effectiveCasterAngle * Mathf.Deg2Rad)
                               * Mathf.Sin(_leftWC.steerAngle * Mathf.Deg2Rad)
                               * mechanicalTrailCoeff;

            float totalMz = (leftSAT + rightSAT + scrubSAT + jackTorque) * satCoeff;

            // Front-axle load modulates the whole rack: heavy in compressions, light over crests.
            if (_staticFrontLoad > 100f)
            {
                totalMz *= Mathf.Pow(Mathf.Clamp(frontLoad / _staticFrontLoad, 0.15f, 2f), 0.45f);
            }

            // Rack-to-rim reduction from the same number the input mapping uses, so torque and
            // angle cannot disagree. steeringWheelTurnRatio is a visual mesh knob and is not it.
            float maxSteer = Mathf.Max(vehicleController.steering.maximumSteerAngle, 1f);
            float steeringRatio = Mathf.Max(_wheelRotationRange / (2f * maxSteer), 1f);

            return totalMz / steeringRatio;
        }

        // ─────────────────────────────────────────────────────────────
        // Main-thread side of the FFB boundary
        // ─────────────────────────────────────────────────────────────

        private FfbSnapshot BuildSnapshot()
        {
            return new FfbSnapshot
            {
                active = true,
                masterGain = Mathf.Max(0f, overallEffectStrength * _overallCoeff),
                gainN = 1f / Mathf.Max(wheelbaseTorque, 0.0001f),
                centeringTorque = _centeringForce,
                steerCurveMul = EvaluateSteerCurve(),
                texGain = roadTextureStrength,
                textureBudget = textureBudget,
                softClipKnee = softClipKnee,
                slewNPerSec = maxSlewNmPerSec,
                wheelbaseTorque = wheelbaseTorque,
                suspensionBumpN = SuspensionBumpN(),
                endStopN = ComputeEndStopN(),
                collisionN = CollisionN(),
                invertOutput = invertFFBOutput,
            };
        }

        // Spring force past lock goes into mixN so the texture budget cannot suppress it.
        // Applied before the slew limiter so it ramps up without a sudden force change.
        private float ComputeEndStopN()
        {
            if (softLockStrength <= 0.001f || Mathf.Abs(_lockOvershoot) < 1e-5f)
            {
                return 0f;
            }

            float overshootDeg = Mathf.Abs(_lockOvershoot) * _wheelRotationRange * 0.5f;
            float ramp = Mathf.Clamp01(overshootDeg / Mathf.Max(softLockRampDeg, 0.1f));
            return -Mathf.Sign(_lockOvershoot) * ramp * softLockStrength;
        }

        // AnimationCurve.Evaluate is not thread safe, so the curve is sampled here and only the
        // scalar crosses to the output thread.
        private float EvaluateSteerCurve()
        {
            if (forceFeedbackEffect == null || forceFeedbackEffect.length == 0)
            {
                return 1f;
            }
            float steerRatio01 = vehicleController.steering.maximumSteerAngle > 0.01f
                ? Mathf.Abs(vehicleController.steering.angle) / vehicleController.steering.maximumSteerAngle
                : 0f;
            return Mathf.Clamp01(forceFeedbackEffect.Evaluate(steerRatio01));
        }

        // Double buffered: fill the spare slot then flip the index. At 60 Hz write against a
        // 333 Hz reader the writer cannot lap the reader.
        private void PublishSnapshot(FfbSnapshot snap)
        {
            int next = 1 - _snapshotIndex;
            snap.publishTime = _clock.Elapsed.TotalSeconds;
            _snapshots[next] = snap;
            System.Threading.Volatile.Write(ref _snapshotIndex, next);
        }

        private FfbSnapshot ReadSnapshot()
        {
            return _snapshots[System.Threading.Volatile.Read(ref _snapshotIndex)];
        }

        private void MarkSnapshotIdle()
        {
            FfbSnapshot idle = ReadSnapshot();
            idle.active = false;
            PublishSnapshot(idle);
        }

        // ─────────────────────────────────────────────────────────────
        // FFB output thread. Nothing below may touch a UnityEngine API
        // other than pure static math (Mathf).
        // ─────────────────────────────────────────────────────────────

        // The provider creates and owns the constant-force effect, because DIInputManager only
        // manages effects it also pushes. Recreated on the main thread whenever a native update
        // fails; scene changes run StopAllFFBEffects and remove it.
        private void EnsureConstantForceEffect()
        {
            if (_constantForceReady || string.IsNullOrEmpty(_ffbDeviceSerial))
            {
                return;
            }
            _constantForceReady = DirectInputManager.DIManager.EnableFFBEffect(
                _ffbDeviceSerial, DirectInputManager.FFBEffects.ConstantForce);
        }

        private void StartFfbThread()
        {
            if (_ffbThread != null)
            {
                if (_ffbThread.IsAlive)
                {
                    return;
                }
                _ffbThread = null;
            }
            _ffbThreadStop = false;
            _ffbThreadStopWarningIssued = false;
            _threadPrevDriveN = 0f;
            _threadTexLowpass = 0f;
            string ownedSerial = _ffbWriterSerial;
            DirectInputManager.DIManager.ExternalFfbWriterLease writerLease = _ffbWriterLease;
            if (string.IsNullOrEmpty(ownedSerial) || writerLease == null)
            {
                return;
            }
            _ffbThread = new System.Threading.Thread(() => FfbThreadLoop(ownedSerial, writerLease))
            {
                IsBackground = true,
                Name = "NWH FFB Output",
                Priority = System.Threading.ThreadPriority.AboveNormal,
            };
            _ffbThread.Start();
        }

        private bool StopFfbThread()
        {
            System.Threading.Thread thread = _ffbThread;
            if (thread == null)
            {
                _ffbWriterLease?.Dispose();
                _ffbWriterLease = null;
                _ffbWriterSerial = null;
                _constantForceReady = false;
                return true;
            }

            // A timed-out native call still owns its lease until the worker's finally block runs.
            // Polling the missing-device path must not repeat the one-second join every FixedUpdate.
            if (_ffbThreadStop && thread.IsAlive)
            {
                return false;
            }

            _ffbThreadStop = true;
            if (thread.IsAlive && !thread.Join(1000))
            {
                if (!_ffbThreadStopWarningIssued)
                {
                    Debug.LogWarning("FFBInputProvider: Timed out waiting for the native FFB update to return. " +
                                     "Device cleanup is deferred so the native effect cannot be destroyed while it is in use.");
                    _ffbThreadStopWarningIssued = true;
                }
                return false;
            }

            _ffbThread = null;
            _ffbWriterLease = null;
            _ffbWriterSerial = null;
            _constantForceReady = false;
            return true;
        }

        private void ReleaseFfbWriterForMissingDevice()
        {
            MarkSnapshotIdle();
            StopFfbThread();
            _ffbDeviceSerial = null;
            _constantForceReady = false;
        }

        private void HandleInputSystemDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is DirectInputDevice directInputDevice))
            {
                return;
            }

            bool becameUnavailable = change == InputDeviceChange.Removed ||
                                     change == InputDeviceChange.Disconnected ||
                                     change == InputDeviceChange.Disabled;
            if (!becameUnavailable)
            {
                return;
            }

            string serial = directInputDevice.description.serial;
            bool ownsDevice = !string.IsNullOrEmpty(serial) &&
                              (string.Equals(serial, _ffbWriterSerial, StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(serial, _ffbDeviceSerial, StringComparison.OrdinalIgnoreCase));
            if (!ownsDevice)
            {
                return;
            }

            ReleaseFfbWriterForMissingDevice();
            RestoreRawInputOverride();
            ZeroAllInputs();
            ZeroAllForces();
        }

        private bool EnsureFfbWriterOwnership(string serial)
        {
            if (string.IsNullOrEmpty(serial))
            {
                return false;
            }

            System.Threading.Thread thread = _ffbThread;
            if (thread != null && thread.IsAlive)
            {
                if (_ffbWriterSerial == serial)
                {
                    // A timed-out shutdown keeps ownership until the native call returns. Do not
                    // revive or recreate its effect if the component is re-enabled in that gap.
                    return !_ffbThreadStop;
                }
                if (!StopFfbThread())
                {
                    return false;
                }
            }
            else if (thread != null)
            {
                _ffbThread = null;
            }

            _ffbWriterLease?.Dispose();
            _ffbWriterLease = DirectInputManager.DIManager.AcquireExternalFfbWriter(serial);
            if (_ffbWriterLease == null)
            {
                _ffbWriterSerial = null;
                return false;
            }
            _ffbWriterSerial = serial;
            return true;
        }

        // Linear interpolation between the two substep samples bracketing 'at'.
        private float SampleRack(double at)
        {
            int write = System.Threading.Volatile.Read(ref _rackWrite);
            if (write == 0)
            {
                return 0f;
            }

            int available = write < RING_SIZE ? write : RING_SIZE;
            RackSample hi = _rackRing[(write - 1) & (RING_SIZE - 1)];
            if (at >= hi.t || available < 2)
            {
                return hi.torque;
            }

            for (int back = 1; back < available; back++)
            {
                RackSample lo = _rackRing[(write - 1 - back) & (RING_SIZE - 1)];
                if (lo.t <= at)
                {
                    double span = hi.t - lo.t;
                    float k = span > 1e-6 ? (float)((at - lo.t) / span) : 1f;
                    return lo.torque + (hi.torque - lo.torque) * k;
                }
                hi = lo;
            }

            return hi.torque;
        }

        // High-pass of the actual rack torque: what is left once the cornering trend is removed
        // is real surface detail, already correct in frequency for the surface and speed.
        private float ThreadTextureN(float rack, FfbSnapshot snap, float deltaTime)
        {
            if (snap.texGain <= 0.001f)
            {
                _threadTexLowpass = rack;
                return 0f;
            }

            float alpha = 1f - Mathf.Exp(-2f * Mathf.PI * TEXTURE_HIGHPASS_CUTOFF_HZ * deltaTime);
            _threadTexLowpass += alpha * (rack - _threadTexLowpass);
            float highPass = rack - _threadTexLowpass;
            return Mathf.Clamp(highPass * snap.gainN * snap.texGain, -0.5f, 0.5f);
        }

        private bool WaitForFfbDeadline(double deadline)
        {
            while (!_ffbThreadStop)
            {
                double remaining = deadline - _clock.Elapsed.TotalSeconds;
                if (remaining <= 0.0)
                {
                    return true;
                }

                if (remaining > 0.002)
                {
                    int sleepMilliseconds = Math.Max(1, (int)((remaining - 0.001) * 1000.0));
                    System.Threading.Thread.Sleep(sleepMilliseconds);
                }
                else if (remaining > 0.0002)
                {
                    System.Threading.Thread.Yield();
                }
                else
                {
                    System.Threading.Thread.SpinWait(32);
                }
            }

            return false;
        }

        private void FfbThreadLoop(string ownedSerial, DirectInputManager.DIManager.ExternalFfbWriterLease writerLease)
        {
            double period = 1.0 / Mathf.Clamp(ffbThreadHz, 120f, 500f);
            double next = _clock.Elapsed.TotalSeconds;
            double previousPass = next - period;

            try
            {
                while (!_ffbThreadStop)
                {
                    period = 1.0 / Mathf.Clamp(ffbThreadHz, 120f, 500f);
                    if (!WaitForFfbDeadline(next))
                    {
                        break;
                    }

                    double now = _clock.Elapsed.TotalSeconds;
                    float elapsed = (float)Math.Max(0.0, now - previousPass);
                    previousPass = now;
                    FfbSnapshot snap = ReadSnapshot();

                // Watchdog: main thread stalled, paused or reloading the domain. Bleed out rather
                // than leaving a latched torque with no owner.
                    float watchdog = 1f;
                    double age = now - snap.publishTime;
                    if (!snap.active || age > 0.25)
                    {
                        watchdog = 0f;
                    }
                    else if (age > 0.1)
                    {
                        watchdog = 1f - (float)((age - 0.1) / 0.15);
                    }

                // One period behind the newest sample so this interpolates instead of
                // extrapolating into a gap.
                    float rack = SampleRack(now - period);
                    float satN = (rack + snap.centeringTorque) * snap.gainN * snap.steerCurveMul;

                    float texture = ThreadTextureN(rack, snap, elapsed) + snap.suspensionBumpN + snap.collisionN;

                // Duck against remaining headroom under the knee rather than a fixed clamp, so
                // detail survives at the grip limit where the SAT is already large.
                    float headroom = Mathf.Max(0f, snap.softClipKnee - Mathf.Abs(satN));
                    float texLimit = Mathf.Min(snap.textureBudget, headroom + snap.textureBudget * 0.25f);
                    texture = Mathf.Clamp(texture, -texLimit, texLimit);

                    float mixN = satN + texture + snap.endStopN;
                    float driveN = SoftClip(mixN, snap.softClipKnee) * snap.masterGain * watchdog;

                    if (snap.slewNPerSec > 0.01f)
                    {
                        float maxStepN = (snap.slewNPerSec / Mathf.Max(snap.wheelbaseTorque, 0.0001f)) * elapsed;
                        driveN = _threadPrevDriveN + Mathf.Clamp(driveN - _threadPrevDriveN, -maxStepN, maxStepN);
                    }
                    _threadPrevDriveN = driveN;

                    if (snap.invertOutput)
                    {
                        driveN = -driveN;
                    }

                    int magnitude = (int)Mathf.Clamp(driveN * DI_MAX_FORCE, DI_MIN_FORCE, DI_MAX_FORCE);
                    if (_constantForceReady
                        && !DirectInputManager.DIManager.UpdateConstantForceSimple(ownedSerial, magnitude))
                    {
                        // Effect went away (scene change tears it down). Main thread recreates it.
                        _constantForceReady = false;
                    }
                    _threadTotalForce = magnitude;
                    _threadSatN = satN * snap.masterGain;
                    _threadTextureN = texture * snap.masterGain;
                    _threadCompression = Mathf.Abs(mixN) > snap.softClipKnee && Mathf.Abs(mixN) > 1e-4f
                        ? (1f - Mathf.Abs(SoftClip(mixN, snap.softClipKnee)) / Mathf.Abs(mixN)) * 100f
                        : 0f;
                    _threadSatNm = rack + snap.centeringTorque;

                    next += period;
                    double finished = _clock.Elapsed.TotalSeconds;
                    if (next <= finished)
                    {
                        next = finished + period;
                    }
                }
            }
            finally
            {
                // The output thread is the sole native constant-force writer. If a driver call
                // delayed shutdown, it releases the latched force itself once that call returns.
                try
                {
                    DirectInputManager.DIManager.UpdateConstantForceSimple(ownedSerial, 0);
                }
                catch
                {
                    // Native plugin teardown may already be in progress during application quit.
                }
                _constantForceReady = false;
                _threadTotalForce = 0;
                _threadSatN = 0f;
                _threadTextureN = 0f;
                _threadCompression = 0f;
                writerLease.Dispose();
            }
        }

        // Asymmetric L/R compression velocity - kerbs, potholes, ruts.
        private float SuspensionBumpN()
        {
            if (_suspensionBumpStrength <= 0.001f || _leftWC == _rightWC)
            {
                return 0f;
            }
            float leftCompVel = _leftWC.spring.compressionVelocity;
            float rightCompVel = _rightWC.spring.compressionVelocity;
            float leftBump = Mathf.Abs(leftCompVel) > _suspensionBumpThreshold ? leftCompVel : 0f;
            float rightBump = Mathf.Abs(rightCompVel) > _suspensionBumpThreshold ? rightCompVel : 0f;

            // Difference only: a symmetric term would ride on Mathf.Sign(0) == +1, pulling the same
            // way on every straight-line bump and flipping as the wheels equalise.
            return (rightBump - leftBump) * _suspensionBumpStrength * 0.1f;
        }

        /// <summary>
        /// Soft clip: linear (full strength) up to 'kneeStart', then compresses smoothly toward
        /// +/-1 so the combined SAT + texture never hard-clips.
        /// </summary>
        private static float SoftClip(float x, float kneeStart)
        {
            kneeStart = Mathf.Clamp(kneeStart, 0.05f, 1f);
            float a = Mathf.Abs(x);
            if (a <= kneeStart)
            {
                return x;
            }
            float range = 1f - kneeStart;
            if (range < 1e-4f)
            {
                return Mathf.Clamp(x, -1f, 1f);
            }
            float compressed = kneeStart + range * (1f - Mathf.Exp(-(a - kneeStart) / range));
            return x < 0f ? -compressed : compressed;
        }

        // Per-substep callback (fired by WheelControllerGroup after every wheel substep).
        // Accumulates the rack torque so the FixedUpdate snapshot carries sub-frame detail.
        private void OnWheelSubstep(float substepDt)
        {
            if (_leftWC == null || _rightWC == null)
            {
                return;
            }
            PushRackSample(ComputeRackTorque());
        }

        // Publishes the sample before the index so the reader never sees a half-written entry.
        private void PushRackSample(float rack)
        {
            int slot = _rackWrite & (RING_SIZE - 1);
            _rackRing[slot].t = _clock.Elapsed.TotalSeconds;
            _rackRing[slot].torque = rack;
            System.Threading.Volatile.Write(ref _rackWrite, _rackWrite + 1);
            _satSubstepLast = rack;
        }

        private void SubscribeSubstep()
        {
            WheelControllerGroup group = _leftWC != null ? _leftWC.rigidbodyGroup : null;
            if (group == _subscribedGroup)
            {
                return; // no change (covers null == null and same group)
            }
            UnsubscribeSubstep();
            if (group != null)
            {
                group.OnSubstepComplete += OnWheelSubstep;
                _subscribedGroup = group;
            }
        }

        private void UnsubscribeSubstep()
        {
            if (_subscribedGroup != null)
            {
                _subscribedGroup.OnSubstepComplete -= OnWheelSubstep;
            }
            _subscribedGroup = null;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ZeroAllInputs();
                ZeroAllForces();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                ZeroAllInputs();
                ZeroAllForces();
            }
        }

        private void OnApplicationQuit()
        {
            StopFfbThread();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= HandleInputSystemDeviceChange;
            bool threadStopped = StopFfbThread();
            RestoreRawInputOverride();
            ZeroAllInputs();
            ZeroAllForces();
            StopAllCoroutines();
            UnsubscribeSubstep();
            if (threadStopped)
            {
                DIInputManager.Instance?.CleanupDevices();
            }
        }
        public override void OnDestroy()
        {
            InputSystem.onDeviceChange -= HandleInputSystemDeviceChange;
            base.OnDestroy();

            StopFfbThread();
            RestoreRawInputOverride();
            Vehicle.onActiveVehicleChanged.RemoveListener(HandleActiveVehicleChange);
            vehicleController?.onCollision.RemoveListener(HandleCollision);

            UnsubscribeSubstep();
            ZeroAllInputs();
            _totalForce = 0;
            _combinedFriction = 0;
            _centeringForce = 0;
            _centerPosition = 0;
        }

        private void ZeroAllInputs()
        {
            _steeringInput = 0f;
            _throttleInput = 0f;
            _brakeInput = 0f;
            _clutchInput = 0f;
            _handbrakeInput = 0f;
            _shiftIntoInput = VehicleInputStates.NO_SHIFT;
            _shiftUpInput = false;
            _shiftDownInput = false;
        }

        // Additive, signed, bounded impulse on the texture bus. Keeps SAT active so the wheel
        // continues to convey grip after an impact.
        private void HandleCollision(Collision collision)
        {
            Rigidbody rb = vehicleController.vehicleRigidbody;
            if (rb == null || rb.mass < 1f)
            {
                return;
            }

            float deltaV = collision.impulse.magnitude / rb.mass;
            float amplitude = Mathf.Clamp01(deltaV / Mathf.Max(collisionFullScaleDeltaV, 0.01f)) * collisionEffectMultiplier;

            // Signed by which side took the hit, so an impact does not always pull the same way.
            float side = Mathf.Sign(Vector3.Dot(collision.impulse, vehicleController.transform.right));
            _collisionN = Mathf.Clamp01(amplitude) * side;
            _collisionDecayFrom = Time.timeAsDouble;
        }

        private float CollisionN()
        {
            if (Mathf.Abs(_collisionN) < 1e-4f)
            {
                return 0f;
            }
            float k = 1f - Mathf.Clamp01((float)(Time.timeAsDouble - _collisionDecayFrom) / 0.12f);
            if (k <= 0f)
            {
                _collisionN = 0f;
                return 0f;
            }
            return _collisionN * k;
        }

        private void HandleActiveVehicleChange(Vehicle previousVehicle, Vehicle currentVehicle)
        {
            RestoreRawInputOverride();
            VehicleController previousVehicleController = previousVehicle as VehicleController;
            previousVehicleController?.onCollision.RemoveListener(HandleCollision);

            VehicleController currentVehicleController = currentVehicle as VehicleController;
            vehicleController = currentVehicleController;
            if (currentVehicleController != null)
            {
                // Remove-before-add so a repeated change to the same vehicle cannot stack listeners.
                currentVehicleController.onCollision.RemoveListener(HandleCollision);
                currentVehicleController.onCollision.AddListener(HandleCollision);
                PrepareVehicle();
            }
            else
            {
                // Nothing compatible to drive - drop the old wheels so no force keeps referencing them.
                _leftWC = null;
                _rightWC = null;
                UnsubscribeSubstep();
                ZeroAllForces();
            }
        }

        // Picks the most-steered axle rather than assuming wheels[0]/[1] - motorcycles and
        // multi-axle vehicles do not order them that way.
        private void SelectSteeredWheels()
        {
            _leftWC = null;
            _rightWC = null;

            WheelGroup best = null;
            float bestSteer = 0f;
            foreach (WheelGroup group in vehicleController.powertrain.wheelGroups)
            {
                if (group == null || group.wheels.Count == 0)
                {
                    continue;
                }
                float steer = Mathf.Abs(group.steerCoefficient);
                if (steer > bestSteer)
                {
                    bestSteer = steer;
                    best = group;
                }
            }

            if (best != null)
            {
                _leftWC = best.wheels[0]?.wheelController;
                _rightWC = best.wheels.Count > 1 ? best.wheels[1]?.wheelController : null;
            }

            // No steered axle declared - fall back to the first two wheels.
            if (_leftWC == null)
            {
                var wheels = vehicleController.powertrain.wheels;
                _leftWC = wheels.Count > 0 ? wheels[0]?.wheelController : null;
                _rightWC = wheels.Count > 1 ? wheels[1]?.wheelController : null;
            }

            // Single steered wheel (motorcycle) drives both slots; ComputeRackTorque sums it once.
            if (_rightWC == null)
            {
                _rightWC = _leftWC;
            }

            // Order by local X so the scrub differential keeps its sign.
            if (_leftWC != null && _rightWC != null && _leftWC != _rightWC &&
                _leftWC.transform.localPosition.x > _rightWC.transform.localPosition.x)
            {
                (_leftWC, _rightWC) = (_rightWC, _leftWC);
            }
        }

        void PrepareVehicle()
        {
            if (vehicleController == null)
            {
                return;
            }

            SelectSteeredWheels();
            if (_leftWC == null || _rightWC == null)
            {
                Debug.LogWarning("FFBInputProvider: Vehicle needs at least one wheel with a WheelController.");
                return;
            }

            _ffbSettings = vehicleController.GetComponent<FFBVehicleSettings>();

            if (_ffbSettings == null)
            {
                _overallCoeff = 1f;
                _lowSpeedFrictionCoeff = 1f;
                _frictionCoeff = 1f;
                _centeringCoeff = 1f;
                _wheelRotationRange = 540f;
                _longitudinalCoeff = 0.5f;
                _scrubRadius = 0.02f;
                _suspensionBumpStrength = suspensionBumpStrength;
                _suspensionBumpThreshold = suspensionBumpThreshold;
                _kingpinOffset = kingpinOffset;
            }
            else
            {
                // Negative means inherit, so 0 stays a legal "off" value.
                _overallCoeff = _ffbSettings.overallCoeff;
                _lowSpeedFrictionCoeff = _ffbSettings.lowSpeedFrictionCoeff;
                _frictionCoeff = _ffbSettings.frictionCoeff;
                _centeringCoeff = _ffbSettings.centeringCoeff;
                _wheelRotationRange = _ffbSettings.wheelRotationRange;
                _longitudinalCoeff = _ffbSettings.longitudinalCoeff;
                _scrubRadius = _ffbSettings.scrubRadius;
                _suspensionBumpStrength = _ffbSettings.suspensionBumpStrength >= 0f ? _ffbSettings.suspensionBumpStrength : suspensionBumpStrength;
                _suspensionBumpThreshold = _ffbSettings.suspensionBumpThreshold >= 0f ? _ffbSettings.suspensionBumpThreshold : suspensionBumpThreshold;
                _kingpinOffset = _ffbSettings.kingpinOffset >= 0f ? _ffbSettings.kingpinOffset : kingpinOffset;
            }

            // From mass, not loadRating - load is clamped to loadRating so a ratio against it can
            // never exceed 1. Even split unless the vehicle overrides it.
            _staticFrontLoad = _ffbSettings != null && _ffbSettings.staticFrontLoadOverride > 0f
                ? _ffbSettings.staticFrontLoadOverride
                : vehicleController.vehicleRigidbody.mass * -Physics.gravity.y * 0.5f;

            // Drop the previous vehicle's torque history and re-subscribe to the new wheel group.
            System.Threading.Volatile.Write(ref _rackWrite, 0);
            _rackWriteSeenAtFixedUpdate = 0;
            _satSubstepLast = 0f;
            _threadPrevDriveN = 0f;
            _threadTexLowpass = 0f;
            MarkSnapshotIdle();
            UnsubscribeSubstep();
            // A disabled provider must not take substep callbacks; FixedUpdate resubscribes on enable.
            if (isActiveAndEnabled)
            {
                SubscribeSubstep();
            }
        }

        private void ApplyRawInputOverride()
        {
            if (vehicleController == null)
            {
                return;
            }

            if (_rawInputVehicle != vehicleController)
            {
                RestoreRawInputOverride();
                _rawInputVehicle = vehicleController;
                _rawInputValueBeforeOverride = vehicleController.steering.useRawInput;
            }

            vehicleController.steering.useRawInput = useDirectInput;
            _rawInputOverrideApplied = true;
        }

        private void RestoreRawInputOverride()
        {
            if (_rawInputOverrideApplied && _rawInputVehicle != null)
            {
                _rawInputVehicle.steering.useRawInput = _rawInputValueBeforeOverride;
            }
            _rawInputVehicle = null;
            _rawInputOverrideApplied = false;
        }

        void SetVehicleInputs()
        {
            // Shift Up
            _shiftUpInput = GetButtonDown(shiftUpButton) ||
                           GetButtonDown(altShiftUpButton);

            // Shift Down
            _shiftDownInput = GetButtonDown(shiftDownButton) ||
                             GetButtonDown(altShiftDownButton);

            _shiftIntoInput = hShifterUse34asDR ? 0 : VehicleInputStates.NO_SHIFT;
            if (hShifterUse34asDR && (GetButtonPressed(shiftInto3rdButton) || GetButtonPressed(shiftInto4thButton)))
            {
                if (GetButtonPressed(shiftInto3rdButton))
                {
                    _shiftIntoInput = 1;
                }
                else if (GetButtonPressed(shiftInto4thButton))
                {
                    _shiftIntoInput = -1;
                }
                else
                {
                    _shiftIntoInput = 0;
                }
            }
            else
            {
                // H-shifter
                if (GetButtonPressed(shiftIntoReverseButton))
                {
                    _shiftIntoInput = -1;
                }
                else if (GetButtonPressed(shiftIntoNeutralButton))
                {
                    _shiftIntoInput = 0;
                }
                else if (GetButtonPressed(shiftInto1stButton))
                {
                    _shiftIntoInput = 1;
                }
                else if (GetButtonPressed(shiftInto2ndButton))
                {
                    _shiftIntoInput = 2;
                }
                else if (GetButtonPressed(shiftInto3rdButton))
                {
                    _shiftIntoInput = 3;
                }
                else if (GetButtonPressed(shiftInto4thButton))
                {
                    _shiftIntoInput = 4;
                }
                else if (GetButtonPressed(shiftInto5thButton))
                {
                    _shiftIntoInput = 5;
                }
                else if (GetButtonPressed(shiftInto6thButton))
                {
                    _shiftIntoInput = 6;
                }
                else if (GetButtonPressed(shiftInto7thButton))
                {
                    _shiftIntoInput = 7;
                }
                else if (GetButtonPressed(shiftInto8thButton))
                {
                    _shiftIntoInput = 8;
                }
                else if (GetButtonPressed(shiftInto9thButton))
                {
                    _shiftIntoInput = 9;
                }
            }
        }

        // A mapping row whose physical input name is blank is never polled by UpdateInputMappings,
        // so currentValue stays at whatever was serialized. Treat those as absent.
        private bool TryGetLiveMapping(string mappingName, out DIInputManager.DeviceInputMapping entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(mappingName))
            {
                return false;
            }

            int? mappingIndex = DIInputManager.Instance.GetMappingByName(mappingName);
            if (!mappingIndex.HasValue)
            {
                return false;
            }

            DIInputManager.DeviceInputMapping candidate = DIInputManager.Instance.inputMappings[mappingIndex.Value];
            if (candidate == null || string.IsNullOrEmpty(candidate.inputName))
            {
                return false;
            }

            entry = candidate;
            return true;
        }

        bool GetButtonPressed(string inputName)
        {
            if (!TryGetLiveMapping(inputName, out DIInputManager.DeviceInputMapping entry))
            {
                return false;
            }

            return entry.inverted ? entry.currentValue < 1 : entry.currentValue > 0;
        }

        bool GetButtonDown(string inputName)
        {
            if (!TryGetLiveMapping(inputName, out DIInputManager.DeviceInputMapping entry))
            {
                return false;
            }

            // Rising edge against the state cached on the previous call; an unseen button counts
            // as released.
            bool currentState = entry.inverted ? entry.currentValue < 1 : entry.currentValue > 0;

            if (!_lastFrameButtonStates.TryGetValue(inputName, out bool lastState))
            {
                lastState = false;
            }

            _lastFrameButtonStates[inputName] = currentState;

            return currentState && !lastState;
        }

        // Distinguishes "mapped and reads 0" from "not mapped at all" - the flip flags turn the
        // latter into a stuck 100% pedal.
        private bool TryGetAxisValue(string axisName, out float value)
        {
            value = 0f;
            if (!TryGetLiveMapping(axisName, out DIInputManager.DeviceInputMapping entry))
            {
                return false;
            }

            value = entry.inverted ? 1f - entry.currentValue : entry.currentValue;
            return true;
        }

        void GetWheelInputs()
        {
            if (DIInputManager.Instance == null)
            {
                return;
            }

            // Steer angle
            if (DIInputManager.Instance.ffbDevice != null)
            {
                _steeringInput = (steeringAxis0to1 ? (((DIInputManager.Instance?.GetFFBDeviceAxisValue(steeringAxis) ?? 0) * 2f) - 1f) :
                                                      (DIInputManager.Instance?.GetFFBDeviceAxisValue(steeringAxis) ?? 0))
                                 * steeringSensitivity;
                float rangeRatio = deviceRotationRange / Mathf.Max(_wheelRotationRange, 1f);
                float scaled = _steeringInput * rangeRatio;
                // Measured before the clamp - past lock the clamp is all that used to happen.
                _lockOvershoot = Mathf.Abs(scaled) > 1f ? scaled - Mathf.Sign(scaled) : 0f;
                _steeringInput = Mathf.Clamp(scaled, -1f, 1f);
            }
            else
            {
                _steeringInput = 0f;
            }

            if (flipSteeringInput)
            {
                _steeringInput = -_steeringInput;
                // Measured pre-flip, so it has to follow the input into the vehicle frame or the
                // end stop pushes the opposite way to the SAT.
                _lockOvershoot = -_lockOvershoot;
            }

            if (_steeringInput < steeringDeadzone && _steeringInput > -steeringDeadzone)
            {
                _steeringInput = 0f;
            }

            // Until a device is acquired the mapping table has no live data: every axis reads 0, and
            // flip*Input (default true) would invert that into a stuck 100% pedal during the ~1s
            // acquisition window. Hold pedals at rest until connected, mirroring the steering guard.
            if (DIInputManager.Instance.ffbDevice == null)
            {
                _throttleInput = 0f;
                _brakeInput = 0f;
                _clutchInput = 0f;
                _handbrakeInput = 0f;
                return;
            }

            // Throttle
            if (TryGetAxisValue(throttleAxis, out float rawThrottle))
            {
                _throttleInput = flipThrottleInput ? 1f - rawThrottle : rawThrottle;
                if (_throttleInput < throttleDeadzone)
                {
                    _throttleInput = 0f;
                }
            }
            else
            {
                _throttleInput = 0f;
            }

            // Brake
            if (TryGetAxisValue(brakeAxis, out float rawBrake))
            {
                _brakeInput = flipBrakeInput ? 1f - rawBrake : rawBrake;
                if (_brakeInput < brakeDeadzone)
                {
                    _brakeInput = 0f;
                }
            }
            else
            {
                _brakeInput = 0f;
            }

            // Clutch
            if (TryGetAxisValue(clutchAxis, out float rawClutch))
            {
                _clutchInput = flipClutchInput ? 1f - rawClutch : rawClutch;
                if (_clutchInput < clutchDeadzone)
                {
                    _clutchInput = 0f;
                }
            }
            else
            {
                _clutchInput = 0f;
            }

            // Handbrake - falls back to the button when no axis is mapped.
            if (TryGetAxisValue(handbrakeAxis, out float rawHandbrake))
            {
                _handbrakeInput = flipHandbrakeInput ? 1f - rawHandbrake : rawHandbrake;
            }
            else
            {
                _handbrakeInput = GetButtonPressed(handbrakeButton) ? 1f : 0f;
            }
            if (_handbrakeInput < handbrakeDeadzone)
            {
                _handbrakeInput = 0f;
            }
        }
        // Clears every effect this provider drives. Safe with no device - DirectInput latches
        // the last constant force, so any exit path has to come through here.
        private void ZeroAllForces()
        {
            _totalForce = 0f;
            _springForce = 0f;
            _combinedFriction = 0f;

            // Tells the thread to bleed out - it, not this, owns the constant force.
            MarkSnapshotIdle();

            DIInputManager manager = DIInputManager.Instance;
            if (manager == null || manager.ffbDevice == null)
            {
                return;
            }

            manager.ConstantForceMagnitude = 0;
            manager.SpringCoefficient = 0;
            manager.FrictionMagnitude = 0;
            manager.DamperMagnitude = 0;
        }

        public override bool EngineStartStop()
        {
            return false;
        }

        public override float Clutch()
        {
            return _clutchInput;
        }

        public override bool ExtraLights()
        {
            return false;
        }

        public override bool HighBeamLights()
        {
            return false;
        }

        public override float Handbrake()
        {
            return _handbrakeInput;
        }

        public override bool HazardLights()
        {
            return false;
        }

        public override float Brakes()
        {
            return _brakeInput;
        }

        public override float Steering()
        {
            return _steeringInput;
        }

        public override bool Horn()
        {
            return false;
        }

        public override bool LeftBlinker()
        {
            return false;
        }

        public override bool LowBeamLights()
        {
            return false;
        }

        public override bool RightBlinker()
        {
            return false;
        }

        public override bool ShiftDown()
        {
            return _shiftDownInput;
        }

        public override int ShiftInto()
        {
            return _shiftIntoInput;
        }

        public override bool ShiftUp()
        {
            return _shiftUpInput;
        }

        public override bool TrailerAttachDetach()
        {
            return false;
        }

        public override float Throttle()
        {
            return _throttleInput;
        }

        public override bool FlipOver()
        {
            return false;
        }

        public override bool Boost()
        {
            return false;
        }

        public override bool CruiseControl()
        {
            return false;
        }
    }
}

#if UNITY_EDITOR
namespace NWH.VehiclePhysics2.Input
{
    [CustomEditor(typeof(FFBInputProvider))]
    public class FFBInputProviderEditor : NUIEditor
    {
        public override bool OnInspectorNUI()
        {
            if (!base.OnInspectorNUI())
            {
                return false;
            }

            FFBInputProvider provider = target as FFBInputProvider;
            if (provider == null)
            {
                drawer.EndEditor(this);
                return false;
            }

            drawer.Info("Input mappings must match DirectInput Manager configuration.");

            // Core Settings
            drawer.BeginSubsection("Core Settings");
            drawer.Field("vehicleController");
            drawer.Field("useDirectInput");
            drawer.Field("hShifterUse34asDR");
            drawer.EndSubsection();

            // Hardware Configuration
            drawer.BeginSubsection("Hardware Configuration");
            drawer.Field("wheelbaseTorque");
            drawer.Field("deviceRotationRange");
            drawer.Field("steeringSensitivity");
            drawer.EndSubsection();

            // Suspension Feedback
            drawer.BeginSubsection("Suspension Feedback");
            drawer.Field("suspensionBumpStrength");
            drawer.Field("suspensionBumpThreshold");
            drawer.EndSubsection();

            // Steering Geometry
            drawer.BeginSubsection("Steering Geometry");
            drawer.Field("casterAngle");
            drawer.Field("kingpinOffset");
            drawer.EndSubsection();

            // Force Feedback Settings
            drawer.BeginSubsection("Force Feedback Settings");
            drawer.Field("forceFeedbackEffect");
            drawer.Field("springEffect");
            drawer.Field("springEffectStrength");
            drawer.Field("lowSpeedFriction");
            drawer.Field("friction");
            drawer.Field("centeringForceStrength");
            drawer.Field("centeringForceOffset");
            drawer.Field("overallEffectStrength");
            drawer.Field("collisionEffectMultiplier");
            drawer.Field("collisionFullScaleDeltaV");
            drawer.Field("invertFFBOutput");
            drawer.Field("softLockStrength");
            drawer.Field("softLockRampDeg");
            drawer.EndSubsection();

            // High-Rate Output & Mixing
            drawer.BeginSubsection("High-Rate Output & Mixing");
            drawer.Field("ffbThreadHz");
            drawer.Field("textureBudget");
            drawer.Field("softClipKnee");
            drawer.Field("maxSlewNmPerSec");
            drawer.EndSubsection();

            // Damping & Centering
            drawer.BeginSubsection("Damping & Centering");
            drawer.Field("damperStrength");
            drawer.Field("damperFadeSpeed");
            drawer.Field("damperHighSpeedFloor");
            drawer.Field("frictionCoeffAmount");
            drawer.Field("suspensionCenteringStrength");
            drawer.EndSubsection();

            // Texture Effects
            drawer.BeginSubsection("Texture Effects");
            drawer.Field("roadTextureStrength");
            drawer.EndSubsection();

            // Input Inversion
            drawer.BeginSubsection("Input Inversion");
            drawer.Field("flipSteeringInput");
            drawer.Field("flipThrottleInput");
            drawer.Field("flipBrakeInput");
            drawer.Field("flipClutchInput");
            drawer.Field("flipHandbrakeInput");
            drawer.EndSubsection();

            // Input Axes
            drawer.BeginSubsection("Input Axes");
            drawer.Field("steeringAxis");
            drawer.Field("steeringAxis0to1");
            drawer.Field("throttleAxis");
            drawer.Field("brakeAxis");
            drawer.Field("clutchAxis");
            drawer.Field("handbrakeAxis");
            drawer.EndSubsection();

            // Input Deadzones
            drawer.BeginSubsection("Input Deadzones");
            drawer.Field("throttleDeadzone");
            drawer.Field("brakeDeadzone");
            drawer.Field("clutchDeadzone");
            drawer.Field("handbrakeDeadzone");
            drawer.Field("steeringDeadzone");
            drawer.EndSubsection();

            // Shifting Buttons
            drawer.BeginSubsection("Shifting Buttons");
            drawer.Field("shiftUpButton");
            drawer.Field("shiftDownButton");
            drawer.Field("altShiftUpButton");
            drawer.Field("altShiftDownButton");
            drawer.Field("shiftIntoReverseButton");
            drawer.Field("shiftIntoNeutralButton");
            drawer.Field("shiftInto1stButton");
            drawer.Field("shiftInto2ndButton");
            drawer.Field("shiftInto3rdButton");
            drawer.Field("shiftInto4thButton");
            drawer.Field("shiftInto5thButton");
            drawer.Field("shiftInto6thButton");
            drawer.Field("shiftInto7thButton");
            drawer.Field("shiftInto8thButton");
            drawer.Field("shiftInto9thButton");
            drawer.Field("handbrakeButton");
            drawer.EndSubsection();

            // Debug Values (only in play mode)
            if (Application.isPlaying)
            {
                drawer.BeginSubsection("Debug Values");
                GUI.enabled = false;
                drawer.Field("_steeringInput");
                drawer.Field("_throttleInput");
                drawer.Field("_brakeInput");
                drawer.Field("_clutchInput");
                drawer.Field("_handbrakeInput");
                drawer.Field("_shiftIntoInput");
                drawer.Field("_shiftUpInput");
                drawer.Field("_shiftDownInput");
                drawer.Field("_totalForce");
                drawer.Field("_springForce");
                drawer.Field("_combinedFriction");
                drawer.Field("_centeringForce");
                drawer.Field("_signedSatNm", true, "Nm", "Signed Column Torque");
                drawer.Field("_primaryForcePct", true, null, "Primary Force %");
                drawer.Field("_effectsForcePct", true, null, "Effects Force %");
                drawer.Field("_totalForcePct", true, null, "Total Force %");
                drawer.Field("_compressionPct", true, null, "Soft Clip Compression %");
                GUI.enabled = true;
                drawer.EndSubsection();
            }

            drawer.EndEditor(this);
            return true;
        }

        public override bool UseDefaultMargins()
        {
            return false;
        }
    }
}

#endif
#endif
