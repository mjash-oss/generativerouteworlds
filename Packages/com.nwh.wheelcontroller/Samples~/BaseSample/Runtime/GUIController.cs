using System.Globalization;
using NWH.Common.SceneManagement;
using NWH.Common.Vehicles;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NWH.WheelController3D
{
    /// <summary>
    /// Demo UI controller for the WheelController3D sample scene.
    /// Adjusts suspension, friction, and surface parameters at runtime.
    /// </summary>
    [RequireComponent(typeof(VehicleChanger))]
    public class GUIController : MonoBehaviour
    {
        public FrictionPreset genericFrictionPreset;
        public FrictionPreset gravelFrictionPreset;
        public FrictionPreset iceFrictionPreset;
        public FrictionPreset snowFrictionPreset;
        public Text           speedText;
        public FrictionPreset tarmacDryFrictionPreset;
        public FrictionPreset tarmacWetFrictionPreset;


        private void Update()
        {
            if (!Vehicle.ActiveVehicle)
            {
                return;
            }

            float speedKmh = Mathf.RoundToInt(Vehicle.ActiveVehicle.Speed * 3.6f);
            speedText.text = Mathf.Abs(speedKmh).ToString(CultureInfo.InvariantCulture);
        }


        private WheelController[] GetActiveVehicleWheels()
        {
            if (!Vehicle.ActiveVehicle)
            {
                return System.Array.Empty<WheelController>();
            }

            return Vehicle.ActiveVehicle.GetComponentsInChildren<WheelController>();
        }


        public void AdjustFriction(FrictionPreset p)
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.activeFrictionPreset = p;
            }
        }


        public void NextVehicle()
        {
            VehicleChanger.Instance.NextVehicle();
        }


        public void DecreaseBump()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.damper.bumpRate -= w.damper.bumpRate * 0.1f;
                w.damper.bumpRate =  Mathf.Clamp(w.damper.bumpRate, 1000f, 5000f);
            }
        }


        public void DecreaseCamber()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                float camber = w.camber - 2f;
                camber   = Mathf.Clamp(camber, -8f, 8f);
                w.camber = camber;
            }
        }


        public void DecreaseRebound()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.damper.reboundRate -= w.damper.reboundRate * 0.1f;
                w.damper.reboundRate =  Mathf.Clamp(w.damper.reboundRate, 1000f, 5000f);
            }
        }


        public void DecreaseSpringLength()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.spring.maxLength -= w.spring.maxLength * 0.1f;
                w.spring.maxLength =  Mathf.Clamp(w.spring.maxLength, 0.15f, 0.6f);
            }
        }


        public void DecreaseSpringStrength()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.spring.maxForce = Mathf.Max(0f, w.spring.maxForce * 0.9f);
            }
        }


        public void IncreaseBump()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.damper.bumpRate += w.damper.bumpRate * 0.1f;
                w.damper.bumpRate =  Mathf.Clamp(w.damper.bumpRate, 1000f, 5000f);
            }
        }


        public void IncreaseCamber()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                float camber = w.camber + 2f;
                camber   = Mathf.Clamp(camber, -8f, 8f);
                w.camber = camber;
            }
        }


        public void IncreaseRebound()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.damper.reboundRate += w.damper.reboundRate * 0.1f;
                w.damper.reboundRate =  Mathf.Clamp(w.damper.reboundRate, 1000f, 5000f);
            }
        }


        public void IncreaseSpringLength()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.spring.maxLength += w.spring.maxLength * 0.1f;
                w.spring.maxLength =  Mathf.Clamp(w.spring.maxLength, 0.15f, 0.6f);
            }
        }


        public void IncreaseSpringStrength()
        {
            foreach (WheelController w in GetActiveVehicleWheels())
            {
                w.spring.maxForce = Mathf.Max(0f, w.spring.maxForce * 1.1f);
            }
        }


        public void LevelReset()
        {
            Scene scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.name);
        }


        public void SurfaceGeneric()
        {
            AdjustFriction(genericFrictionPreset);
        }


        public void SurfaceGravel()
        {
            AdjustFriction(gravelFrictionPreset);
        }


        public void SurfaceIce()
        {
            AdjustFriction(iceFrictionPreset);
        }


        public void SurfaceSnow()
        {
            AdjustFriction(snowFrictionPreset);
        }


        public void SurfaceTarmacDry()
        {
            AdjustFriction(tarmacDryFrictionPreset);
        }


        public void SurfaceTarmacWet()
        {
            AdjustFriction(tarmacWetFrictionPreset);
        }

    }
}
