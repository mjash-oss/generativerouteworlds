// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region

using System.Collections;
using NWH.WheelController3D;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

#endregion

namespace NWH.VehiclePhysics2.Demo.VehicleOverview
{
    public class WheelUI : MonoBehaviour
    {
        public Image  bgImage;
        public Slider latSlipSlider;
        public Slider lngSlipSlider;
        public Slider loadSlider;
        public Color  maxTorqueColor;

        public Color           noTorqueColor;
        public Slider          torqueSlider;

        [FormerlySerializedAs("wheelUAPI")]
        public WheelController wheelController;

        private float _maxTorque;
        private float _smoothLatSlip;
        private float _smoothLngSlip;
        private float _smoothLoad;

        private float             _smoothTorque;
        private VehicleController _vc;


        public void Start()
        {
            _vc = VehicleOverview.Instance.vc;
            _maxTorque = 9600f * _vc.powertrain.engine.maxPower / _vc.powertrain.engine.revLimiterRPM *
                         _vc.powertrain.transmission.GetGearRatio(1);
            _maxTorque = Mathf.Max(_maxTorque, 1f);

            StartCoroutine(UpdateCoroutine());
        }


        private void OnDestroy()
        {
            StopAllCoroutines();
        }


        private IEnumerator UpdateCoroutine()
        {
            WaitForSeconds wait = new WaitForSeconds(0.033f);
            while (true)
            {
                float dt = 0.033f;
                float t  = 1f - Mathf.Exp(-8f * dt); // ~0.125 s time constant
                _smoothTorque  = Mathf.Lerp(_smoothTorque,  Mathf.Abs(wheelController.motorTorque), t);
                _smoothLoad    = Mathf.Lerp(_smoothLoad,    wheelController.load,                   t);
                _smoothLatSlip = Mathf.Lerp(_smoothLatSlip, wheelController.absFrictionSlip.y,      t);
                _smoothLngSlip = Mathf.Lerp(_smoothLngSlip, wheelController.absFrictionSlip.x,      t);

                bgImage.color       = Color.Lerp(noTorqueColor, maxTorqueColor, _smoothTorque / _maxTorque);
                loadSlider.value    = Mathf.Clamp01(_smoothLoad / wheelController.loadRating);
                lngSlipSlider.value = Mathf.Clamp01(_smoothLngSlip / 1f);
                latSlipSlider.value = Mathf.Clamp01(_smoothLatSlip / 1f);
                torqueSlider.value  = Mathf.Clamp01(_smoothTorque / _maxTorque);

                yield return wait;
            }
        }
    }
}
