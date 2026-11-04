// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#if UNITY_EDITOR && PUN_2_OR_NEWER

#region

using NWH.NUI;
using UnityEditor;

#endregion

namespace NWH.VehiclePhysics2.Multiplayer
{
    [CustomEditor(typeof(PhotonMultiplayerVehicle))]
    [CanEditMultipleObjects]
    public class PhotonMultiplayerVehicleEditor : NUIEditor
    {
        public override bool OnInspectorNUI()
        {
            if (!base.OnInspectorNUI())
            {
                return false;
            }

            if (target is not PhotonMultiplayerVehicle)
            {
                drawer.EndEditor();
                return false;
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
