// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using NWH.NUI;
using UnityEditor;
#endif
#endregion

namespace NWH.VehiclePhysics2.Input
{
    /// <summary>
    /// Per-vehicle force feedback settings. When assigned to a vehicle, these coefficients
    /// multiply the forces calculated by FFBInputProvider to produce the final force.
    /// </summary>
    public class FFBVehicleSettings : MonoBehaviour, ISerializationCallbackReceiver
    {
        private const int CurrentSerializationVersion = 1;

        [SerializeField, HideInInspector]
        private int _serializationVersion;

        /// <summary>
        /// Centering force coefficient for this vehicle.
        /// </summary>
        [Range(0, 3)]
        [Tooltip("Centering force coefficient for this vehicle.")]
        public float centeringCoeff = 1f;

        /// <summary>
        /// Friction strength for this vehicle.
        /// </summary>
        [Range(0, 3)]
        [Tooltip("Friction strength for this vehicle.")]
        public float frictionCoeff = 1f;

        /// <summary>
        /// Low speed friction strength for this vehicle.
        /// </summary>
        [Range(0, 3)]
        [Tooltip("Low speed friction strength for this vehicle.")]
        public float lowSpeedFrictionCoeff = 1f;

        /// <summary>
        /// Overall force feedback strength for this vehicle.
        /// </summary>
        [Range(0, 3)]
        [Tooltip("Overall force feedback strength for this vehicle.")]
        public float overallCoeff = 1f;

        /// <summary>
        /// Self aligning torque strength for this vehicle.
        /// </summary>
        [Range(0.1f, 3f)]
        [Tooltip("Self aligning torque strength for this vehicle.")]
        [FormerlySerializedAs("satCoeff")]
        public float satCoefficient = 1f;

        /// <summary>
        /// Multiplier on the caster/kingpin jacking term, which derives steering weight from
        /// vertical load. Survives a slide because it does not depend on lateral force.
        /// 0 = tire-model trail only.
        /// </summary>
        [Range(0f, 2f)]
        [Tooltip("Multiplier on the caster/kingpin jacking term. 0 = tire-model trail only (very light), 0.2 = rally baseline, >1 = exaggerated weight.")]
        public float mechanicalTrailCoeff = 0.2f;

        /// <summary>
        /// Lateral kingpin-to-contact-patch offset in metres. Sets how much vertical load turns
        /// into steering weight through caster and kingpin inclination. Negative = use the
        /// provider's global value.
        /// </summary>
        [Range(-1f, 0.15f)]
        [Tooltip("Kingpin offset (m). Drives load-based steering weight - parking effort and crest lightening. Negative = use global.")]
        public float kingpinOffset = -1f;

        /// <summary>
        /// Measured static front axle load in Newtons. Normalises the rack load modulation.
        /// 0 = estimate as half the vehicle weight.
        /// </summary>
        [Tooltip("Static front axle load (N). 0 = estimate as half the vehicle weight.")]
        public float staticFrontLoadOverride = 0f;

        /// <summary>
        /// Caster angle in degrees for this vehicle's steering-weight term. Overrides the
        /// FFBInputProvider's global value when > 0. Typical: 3-7° road cars, 5-8° rally cars.
        /// </summary>
        [Range(0f, 15f)]
        [Tooltip("Caster angle in degrees for the steering-weight term. 0 = use the provider's global value.")]
        public float casterAngle = 0f;

        /// <summary>
        /// The steering wheel rotation range for this vehicle in degrees.
        /// </summary>
        [Tooltip("Steering wheel rotation range in degrees.")]
        public float wheelRotationRange = 540f;

        /// <summary>
        /// Longitudinal force contribution to steering torque.
        /// Simulates scrub radius effect during braking/acceleration.
        /// </summary>
        [Range(0f, 2f)]
        [Tooltip("Longitudinal force contribution. Feel braking/acceleration through steering.")]
        public float longitudinalCoeff = 0.5f;



        /// <summary>
        /// Scrub radius in meters for longitudinal torque calculation.
        /// Typical: 0.01-0.03m for road cars.
        /// </summary>
        [Range(0f, 0.05f)]
        [Tooltip("Scrub radius (m). Affects longitudinal force steering torque.")]
        public float scrubRadius = 0.02f;

        /// <summary>
        /// Steering feedback strength for suspension bumps: curbs, potholes, and road texture.
        /// Negative = use the provider's global value, so 0 can mean off.
        /// </summary>
        [Range(-1f, 2f)]
        [Tooltip("Suspension bump feedback strength. Negative = use global, 0 = off.")]
        public float suspensionBumpStrength = -1f;

        /// <summary>
        /// Minimum suspension velocity (m/s) to trigger bump feedback. Lower is more sensitive.
        /// Negative = use the provider's global value.
        /// </summary>
        [Range(-1f, 2f)]
        [Tooltip("Minimum velocity to trigger bump feedback (m/s). Negative = use global, lower = more sensitive.")]
        public float suspensionBumpThreshold = -1f;






        // Public serialized beta fields remain present so existing scripts compile and authored
        // values survive an upgrade. Their fixed-frequency/synthetic effects are no longer used.
        #region Deprecated v14 beta compatibility fields
        [System.Obsolete("Scrub detail is now derived from measured rack force; use scrubRadius and roadTextureStrength on the provider.")]
        [HideInInspector] public float scrubEffectStrength = 0.3f;
        [System.Obsolete("The legacy relaxation filter was replaced by high-rate rack-force sampling.")]
        [HideInInspector] public float relaxationTime = 0.06f;
        [System.Obsolete("Use longitudinalCoeff and scrubRadius.")]
        [HideInInspector] public float longitudinalWeightTransferStrength = 0f;
        [System.Obsolete("The fixed-frequency engine oscillator was removed.")]
        [HideInInspector] public float engineResonanceStrength = 0f;
        [System.Obsolete("The fixed-frequency engine oscillator was removed.")]
        [HideInInspector] public float engineResonanceRpmFalloff = 0f;
        [System.Obsolete("The fixed-frequency engine oscillator was removed.")]
        [HideInInspector] public float engineResonanceSpeedFalloff = 0f;
        [System.Obsolete("Use springEffectStrength or suspensionCenteringStrength on FFBInputProvider.")]
        [HideInInspector] public float trueCenterSpringStrength = 0f;
        #endregion

        public void OnBeforeSerialize()
        {
            _serializationVersion = CurrentSerializationVersion;
        }

        public void OnAfterDeserialize()
        {
            if (_serializationVersion < 1)
            {
                // In v14 Beta 2, 0 meant "inherit" for these fields. The new negative sentinel
                // must not reinterpret an existing serialized 0 as an explicit "off" override.
                if (suspensionBumpStrength == 0f)
                {
                    suspensionBumpStrength = -1f;
                }
                if (suspensionBumpThreshold == 0f)
                {
                    suspensionBumpThreshold = -1f;
                }
            }

            _serializationVersion = CurrentSerializationVersion;
        }

        // Alias for scripts still calling satCoeff.
        [System.Obsolete("Use satCoefficient instead")]
        public float satCoeff { get => satCoefficient; set => satCoefficient = value; }
    }
}

#if UNITY_EDITOR
namespace NWH.VehiclePhysics2.Input
{
    [CustomEditor(typeof(FFBVehicleSettings))]
    public class FFBVehicleSettingsEditor : NUIEditor
    {
        public override bool OnInspectorNUI()
        {
            if (!base.OnInspectorNUI())
            {
                return false;
            }

            drawer.Info("Vehicle-specific FFB settings.");

            drawer.BeginSubsection("Force Scaling");
            drawer.Field("overallCoeff");
            drawer.Field("satCoefficient", true, null, "Self Aligning Torque Coeff");
            drawer.Field("mechanicalTrailCoeff");
            drawer.Field("centeringCoeff");
            drawer.EndSubsection();

            drawer.BeginSubsection("Steering Geometry");
            drawer.Field("casterAngle");
            drawer.Field("kingpinOffset");
            drawer.Field("wheelRotationRange");
            drawer.Field("staticFrontLoadOverride");
            drawer.EndSubsection();

            drawer.BeginSubsection("Friction");
            drawer.Field("frictionCoeff");
            drawer.Field("lowSpeedFrictionCoeff");
            drawer.EndSubsection();

            drawer.BeginSubsection("Advanced Physics");
            drawer.Field("longitudinalCoeff");
            drawer.Field("scrubRadius");
            drawer.EndSubsection();

            drawer.BeginSubsection("Suspension Feedback");
            drawer.Field("suspensionBumpStrength");
            drawer.Field("suspensionBumpThreshold");
            drawer.EndSubsection();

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
