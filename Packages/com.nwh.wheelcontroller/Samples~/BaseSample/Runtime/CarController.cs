using NWH.Common.Vehicles;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
using NWH.NUI;
#endif

namespace NWH.WheelController3D
{
    /// <summary>
    /// Wrapper for the wheel, containing wheel-specific settings
    /// </summary>
    [Serializable]
    public class _Wheel
    {
        public bool            power;
        public bool            steer;
        public bool handbrake;

        [FormerlySerializedAs("wheelUAPI")]
        public WheelController wheelController;
    }

    /// <summary>
    /// Basic arcade car controller for the WheelController3D demo.
    /// Not a complete vehicle simulation; see NWH Vehicle Physics 2.
    /// Inherits from Vehicle for VehicleChanger compatibility.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : Vehicle
    {
        /// <summary>
        /// Maximum brake torque to be applied to the wheel.
        /// Also used for handbrake.
        /// </summary>
        public float maxBrakeTorque = 3000f;
        
        /// <summary>
        /// Maximum motor torque to be applied to the wheel.
        /// No powertrain is simulated and angular velocity has no artificial cap,
        /// so excessive motor torque can spin the wheel to very high angular velocities.
        /// </summary>
        public float maxMotorTorque = 1000f;
        
        /// <summary>
        /// Maximum steering angle in degrees of the wheels that have steer set to true.
        /// This angle is used at ~0 velocity and interpolated towards the minSteerAngle
        /// as the speed increases.
        /// </summary>
        public float maxSteeringAngle = 35;
        
        /// <summary>
        /// Minimum steering angle. Steering angle is interpolated between max and min angles
        /// as the speed increases, with the minSteeringAngle achieved at about ~20m/s. This
        /// prevents jerky vehicle control and spinning out at higher speeds.
        /// Simplified implementation.
        /// </summary>
        public float minSteeringAngle = 20;
        
        /// <summary>
        /// List of wheel containers for this vehicle.
        /// </summary>
        public List<_Wheel> wheels;

        protected float smoothXAxis;
        protected float xAxis;
        protected float xAxisVelocity;
        protected float yAxis;

        private Rigidbody      _rigidbody;
        private CarInputActions _carInputActions;
        
        
        public override void Awake()
        {
            base.Awake();

            _rigidbody = GetComponent<Rigidbody>();
            if (_rigidbody == null)
            {
                _rigidbody = gameObject.AddComponent<Rigidbody>();
            }

            _carInputActions = new CarInputActions();
        }

        
        /// <summary>
        /// Holds the action map enabled only while the vehicle is, so parked cars own no live input.
        /// </summary>
        public override void OnEnable()
        {
            base.OnEnable();

            _carInputActions?.Enable();
        }


        /// <summary>
        /// Resets the wheel torque and steering values since
        /// FixedUpdate() is not run when behaviour is disabled.
        /// </summary>
        public override void OnDisable()
        {
            base.OnDisable();

            _carInputActions?.Disable();

            for (int i = 0; i < wheels.Count; i++)
            {
                WheelController wc = wheels[i].wheelController;
                if (wc == null)
                {
                    continue;
                }

                wc.brakeTorque = maxBrakeTorque;
                wc.motorTorque = 0f;
                wc.steerAngle = 0f;
            }

            smoothXAxis   = 0f;
            xAxisVelocity = 0f;
        }


        /// <summary>
        /// Cleanup input actions on destroy.
        /// </summary>
        protected void OnDestroy()
        {
            if (_carInputActions != null)
            {
                _carInputActions.Disable();
                _carInputActions.Dispose();
            }
        }

        
        /// <summary>
        /// Not run while the vehicle is disabled (Behaviour.enabled), since v11.13f.
        /// </summary>
        public override void FixedUpdate()
        {
            base.FixedUpdate();

            xAxis = _carInputActions.CarControls.Steering.ReadValue<float>();
            yAxis = _carInputActions.CarControls.Throttle.ReadValue<float>();
            bool spaceHeld = _carInputActions.CarControls.Handbrake.ReadValue<float>() > 0.5f;
            smoothXAxis = Mathf.SmoothDamp(smoothXAxis, xAxis, ref xAxisVelocity, 0.12f);

            for (int i = 0; i < wheels.Count; i++)
            {
                _Wheel w = wheels[i];
                WheelController wc = w.wheelController;
                if (wc == null)
                {
                    continue;
                }

                wc.brakeTorque = 0f;
                wc.motorTorque = 0f;

                if ( w.handbrake && spaceHeld)
                {
                    wc.brakeTorque = maxBrakeTorque;
                }

                if (SpeedSigned < -0.4f && yAxis > 0.1f || SpeedSigned > 0.4f && yAxis < -0.1f)
                {
                    wc.brakeTorque = Mathf.Max(wc.brakeTorque, maxBrakeTorque * Mathf.Abs(yAxis));
                }

                if (w.power &&
                    ((SpeedSigned >= -0.5f && yAxis > 0.1f) || (SpeedSigned <= 0.5f && yAxis < -0.1f)))
                {
                    wc.motorTorque = maxMotorTorque * yAxis;
                }
                
                if (w.steer)
                {
                    wc.steerAngle = Mathf.Lerp(maxSteeringAngle, minSteeringAngle, Speed * 0.04f) * smoothXAxis;
                }
            }
        }
        
        
        /// <summary>
        /// Set defaults.
        /// </summary>
        private void Reset()
        {
            maxBrakeTorque = 3000f;
            maxMotorTorque = 1000f;
            maxSteeringAngle = 35f;
            minSteeringAngle = 20f;

            wheels = new List<_Wheel>();

            WheelController[] wheelControllers = GetComponentsInChildren<WheelController>(true);

            // Front-to-rear by local Z so the steer/handbrake assignment below lands on the right axles.
            Transform root = transform;
            System.Array.Sort(wheelControllers,
                              (a, b) => root.InverseTransformPoint(b.transform.position).z
                                            .CompareTo(root.InverseTransformPoint(a.transform.position).z));

            for (int i = 0; i < wheelControllers.Length; i++)
            {
                WheelController wc = wheelControllers[i];
                wheels.Add(new _Wheel()
                           {
                               wheelController = wc,
                               steer           = i < 2,
                               power           = true,
                               handbrake       = i > 1
                           });
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>
    ///     Editor for WheelController.
    /// </summary>
    [CustomEditor(typeof(CarController))]
    [CanEditMultipleObjects]
    public class CarControllerEditor : NUIEditor
    {
        public override bool OnInspectorNUI()
        {
            if (!base.OnInspectorNUI())
            {
                return false;
            }

            drawer.Info(
                "This is a minimalistic car controller intended for demo purposes. The vehicle behavior will not be representative " +
                "of a real vehicle since powertrain is not simulated, there are no differentials, etc. For a complete vehicle solution using WheelController3D " +
                "check out NWH Vehicle Physics 2.");

            drawer.BeginSubsection("Torque");
            drawer.Field("maxMotorTorque");
            drawer.Field("maxBrakeTorque");
            drawer.EndSubsection();

            drawer.BeginSubsection("Steering");
            drawer.Field("maxSteeringAngle");
            drawer.Field("minSteeringAngle");
            drawer.EndSubsection();

            drawer.BeginSubsection("Wheels");
            drawer.ReorderableList("wheels");
            drawer.EndSubsection();

            drawer.BeginSubsection("Vehicle");
            drawer.Field("isPlayerControllable");
            drawer.EndSubsection();

            drawer.EndEditor(this);
            return true;
        }
    }


    /// <summary>
    ///     Editor for _Wheel.
    /// </summary>
    [CustomPropertyDrawer(typeof(_Wheel))]
    public class _WheelPropertyDrawer : NUIPropertyDrawer
    {
        public override bool OnNUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (!base.OnNUI(position, property, label))
            {
                return false;
            }

            drawer.Field("wheelController");
            drawer.Field("power");
            drawer.Field("steer");
            drawer.Field("handbrake");

            drawer.EndProperty();
            return true;
        }
    }
#endif
}

