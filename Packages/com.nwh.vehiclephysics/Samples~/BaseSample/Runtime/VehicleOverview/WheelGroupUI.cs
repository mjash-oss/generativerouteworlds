// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region

using NWH.VehiclePhysics2.Powertrain.Wheel;
using NWH.WheelController3D;
using UnityEngine;

#endregion

namespace NWH.VehiclePhysics2.Demo.VehicleOverview
{
    public class WheelGroupUI : MonoBehaviour
    {
        public GameObject axleUIPrefab;
        public GameObject wheelUIPrefab;

        private WheelGroup _wheelGroup;


        public void Initialize(WheelGroup wheelGroup)
        {
            _wheelGroup = wheelGroup;
        }


        private void Start()
        {
            for (int i = 0; i < _wheelGroup.Wheels.Count; i++)
            {
                if (i > 0)
                {
                    InstantiateAxleUI();
                }

                InstantiateWheelUI(_wheelGroup.Wheels[i].wheelController);
            }
        }


        private WheelUI InstantiateWheelUI(WheelController wheelController)
        {
            WheelUI wheelUI = Instantiate(wheelUIPrefab, transform).GetComponent<WheelUI>();
            wheelUI.wheelController = wheelController;
            return wheelUI;
        }


        private void InstantiateAxleUI()
        {
            Instantiate(axleUIPrefab, transform);
        }
    }
}