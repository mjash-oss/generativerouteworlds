// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region

using System.Collections.Generic;
using NWH.Common.Vehicles;
using NWH.VehiclePhysics2.Powertrain.Wheel;
using UnityEngine;

#endregion

namespace NWH.VehiclePhysics2.Demo.VehicleOverview
{
    public class VehicleOverview : MonoBehaviour
    {
        public static VehicleOverview Instance;
        public        Transform       parent;

        public VehicleController vc;
        public GameObject        wheelGroupPrefab;

        private readonly List<WheelGroupUI> wheelGroupUIs = new();
        private          VehicleController  _prevVc;


        private void Clear()
        {
            foreach (Transform t in parent)
            {
                if (t.name == "VehicleOverviewLegend")
                {
                    continue;
                }

                Destroy(t.gameObject);
            }

            wheelGroupUIs.Clear();
        }


        private void Initialize()
        {
            Clear();

            foreach (WheelGroup wheelGroup in vc.powertrain.wheelGroups)
            {
                wheelGroupUIs.Add(InitGroupUI(wheelGroup));
            }
        }


        private void Awake()
        {
            Instance = this;
        }


        private void Update()
        {
            vc = Vehicle.ActiveVehicle as VehicleController;
            if (!vc)
            {
                // Keyed off the generated rows, not _prevVc - a destroyed vehicle handle reads as false.
                if (wheelGroupUIs.Count > 0)
                {
                    Clear();
                }

                _prevVc = null;
                return;
            }

            if (_prevVc != vc)
            {
                Initialize();
            }

            _prevVc = vc;
        }


        private WheelGroupUI InitGroupUI(WheelGroup wheelGroup)
        {
            WheelGroupUI wheelGroupUI = Instantiate(wheelGroupPrefab, parent).GetComponent<WheelGroupUI>();
            wheelGroupUI.Initialize(wheelGroup);
            return wheelGroupUI;
        }
    }
}