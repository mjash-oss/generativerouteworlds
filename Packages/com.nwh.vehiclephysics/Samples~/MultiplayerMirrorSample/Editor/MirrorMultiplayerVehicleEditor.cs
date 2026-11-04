// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#if UNITY_EDITOR && MIRROR

#region

using NWH.NUI;
using UnityEditor;

#endregion

namespace NWH.VehiclePhysics2.Multiplayer
{
    [CustomEditor(typeof(MirrorMultiplayerVehicle))]
    [CanEditMultipleObjects]
    public class MirrorMultiplayerVehicleEditor : NUIEditor
    {
        public override bool OnInspectorNUI()
        {
            if (!base.OnInspectorNUI())
            {
                return false;
            }

            MirrorMultiplayerVehicle mmv = target as MirrorMultiplayerVehicle;

            drawer.EndEditor();
            return true;
        }


        public override bool UseDefaultMargins()
        {
            return false;
        }
    }
}

#endif