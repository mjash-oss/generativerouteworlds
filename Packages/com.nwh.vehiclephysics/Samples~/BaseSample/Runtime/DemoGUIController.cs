// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region

using NWH.Common.Input;
using NWH.Common.SceneManagement;
using NWH.Common.Vehicles;
using NWH.VehiclePhysics2.Damage;
using NWH.VehiclePhysics2.Modules.ABS;
using NWH.VehiclePhysics2.Modules.Aerodynamics;
using NWH.VehiclePhysics2.Modules.AirSteer;
using NWH.VehiclePhysics2.Modules.ArcadeModule;
using NWH.VehiclePhysics2.Modules.ESC;
using NWH.VehiclePhysics2.Modules.FlipOver;
using NWH.VehiclePhysics2.Modules.TCS;
using NWH.VehiclePhysics2.Modules.Trailer;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#endregion

namespace NWH.VehiclePhysics2.Demo
{
    /// <summary>
    /// Written only for demo purposes.
    /// Messy code ahead - you have been warned!
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class DemoGUIController : MonoBehaviour
    {
        public static Color disabledColor = new Color32(66, 66,  66, 255);
        public static Color enabledColor  = new Color32(76, 175, 80, 255);

        public Button absButton;
        public Button aeroButton;
        public Button airSteerButton;
        public Button arcadeButton;
        public Slider brakeSlider;
        public Slider clutchSlider;
        public Button damageButton;
        public Slider damageSlider;
        public Button escButton;
        public Slider handbrakeSlider;
        public Button helpButton;

        public GameObject helpWindow;
        public Slider     horizontalLeftSlider;
        public Slider     horizontalRightSlider;

        public Text   promptText;
        public Button repairButton;

        public Button     resetButton;
        public Button     settingsButton;
        public GameObject settingsWindow;
        public Button     tcsButton;
        public Button     telemetryButton;
        public GameObject telemetryWindow;

        public Slider throttleSlider;
        public Text   turboBoostReadout;

        public  Text               turboBoostTitle;
        private ABSModule          _absModule;
        private AerodynamicsModule _aeroModule;
        private AirSteerModule     _airSteerModule;
        private ArcadeModule       _arcadeModule;
        private Canvas             _canvas;

        private ESCModule         _escModule;
        private FlipOverModule    _flipOverModule;
        private VehicleController _prevVc;
        private TCSModule         _tcsModule;
        private bool              _toggleGUI;

        private TrailerHitchModule _trailerHitchModule;

        private VehicleController _vc;


        private void Start()
        {
            absButton.onClick.AddListener(ToggleABS);
            tcsButton.onClick.AddListener(ToggleTCS);
            escButton.onClick.AddListener(ToggleESC);
            aeroButton.onClick.AddListener(ToggleAero);
            airSteerButton.onClick.AddListener(ToggleAirSteer);
            arcadeButton.onClick.AddListener(ToggleArcade);
            damageButton.onClick.AddListener(ToggleDamage);
            repairButton.onClick.AddListener(RepairDamage);

            helpButton.onClick.AddListener(ToggleHelpWindow);
            telemetryButton.onClick.AddListener(ToggleTelemetryWindow);
            settingsButton.onClick.AddListener(ToggleSettingsWindow);

            resetButton.onClick.AddListener(ResetScene);

            _canvas = GetComponent<Canvas>();
        }


        private void Update()
        {
            _vc = Vehicle.ActiveVehicle as VehicleController;

            promptText.text = "";

            _toggleGUI = InputProvider.CombinedInput<SceneInputProviderBase>(i => i.ToggleGUI());
            if (_toggleGUI)
            {
                _canvas.enabled = !_canvas.enabled;
            }

            // On foot there is no active vehicle, so the enter prompt has to come before the null check.
            if (VehicleChanger.Instance != null
                && VehicleChanger.Instance.location == VehicleChanger.CharacterLocation.Near)
            {
                promptText.text += "Press V / Select (Xbox/PS) to enter the vehicle.\r\n";
            }

            if (_vc == null)
            {
                ClearVehicleReadouts();
                return;
            }

            if (VehicleChanger.Instance != null
                && VehicleChanger.Instance.location == VehicleChanger.CharacterLocation.Inside
                && _vc.VelocityMagnitude < VehicleChanger.Instance.maxEnterExitVehicleSpeed)
            {
                promptText.text += "Press V / Select (Xbox/PS) to exit/change the vehicle.\r\n";
            }

            if (_vc != _prevVc)
            {
                _trailerHitchModule = _vc.GetComponent<TrailerHitchModuleWrapper>()?.GetModule() as TrailerHitchModule;
                _flipOverModule     = _vc.GetComponent<FlipOverModuleWrapper>()?.GetModule() as FlipOverModule;
                _absModule          = _vc.GetComponent<ABSModuleWrapper>()?.GetModule() as ABSModule;
                _tcsModule          = _vc.GetComponent<TCSModuleWrapper>()?.GetModule() as TCSModule;
                _escModule          = _vc.GetComponent<ESCModuleWrapper>()?.GetModule() as ESCModule;
                _aeroModule         = _vc.GetComponent<AerodynamicsModuleWrapper>()?.GetModule() as AerodynamicsModule;
                _arcadeModule       = _vc.GetComponent<ArcadeModuleWrapper>()?.GetModule() as ArcadeModule;
                _airSteerModule     = _vc.GetComponent<AirSteerModuleWrapper>()?.GetModule() as AirSteerModule;
            }

            if (!_vc.IsInitialized)
            {
                return;
            }

            throttleSlider.value        = Mathf.Clamp01(_vc.input.InputSwappedThrottle);
            brakeSlider.value           = Mathf.Clamp01(_vc.input.InputSwappedBrakes);
            // Keep this a pedal display like the throttle and brake bars. clutchInput is the inverse
            // engagement value (1 = engaged), while input.Clutch is 1 when the pedal is pressed.
            clutchSlider.value          = Mathf.Clamp01(_vc.input.Clutch);
            handbrakeSlider.value       = Mathf.Clamp01(_vc.input.states.handbrake);
            horizontalLeftSlider.value  = Mathf.Clamp01(-_vc.input.Steering);
            horizontalRightSlider.value = Mathf.Clamp01(_vc.input.Steering);

            if (_trailerHitchModule is { trailerInRange: true, attached: false, })
            {
                promptText.text += "Press T / X (Xbox) / Square (PS) to attach the trailer.\r\n";
            }

            if (_flipOverModule is { flipOverActivation: FlipOverModule.FlipOverActivation.Manual, flippedOver: true, })
            {
                promptText.text += "Press M to recover the vehicle.\r\n";
            }

            // A module the current vehicle does not have reads as disabled, not as the previous vehicle's state.
            absButton.targetGraphic.color      = _absModule      != null && _absModule.state.isEnabled ? enabledColor : disabledColor;
            tcsButton.targetGraphic.color      = _tcsModule      != null && _tcsModule.state.isEnabled ? enabledColor : disabledColor;
            escButton.targetGraphic.color      = _escModule      != null && _escModule.state.isEnabled ? enabledColor : disabledColor;
            aeroButton.targetGraphic.color     = _aeroModule     != null && _aeroModule.state.isEnabled ? enabledColor : disabledColor;
            airSteerButton.targetGraphic.color = _airSteerModule != null && _airSteerModule.state.isEnabled ? enabledColor : disabledColor;
            arcadeButton.targetGraphic.color   = _arcadeModule   != null && _arcadeModule.state.isEnabled ? enabledColor : disabledColor;

            if (turboBoostTitle != null)
            {
                if (_vc.powertrain.engine.forcedInduction.useForcedInduction)
                {
                    turboBoostTitle.text   = "Turbo Boost";
                    turboBoostReadout.text = (_vc.powertrain.engine.forcedInduction.boost * 100f).ToString("F0") + " %";
                }
                else
                {
                    turboBoostTitle.text   = "";
                    turboBoostReadout.text = "";
                }
            }

            DamageHandler damageHandler = _vc.GetComponent<DamageHandler>();
            damageButton.targetGraphic.color = damageHandler != null && damageHandler.enabled ? enabledColor : disabledColor;
            damageSlider.value               = damageHandler != null ? damageHandler.damage : 0f;

            _prevVc = _vc;
        }


        // No active vehicle - nothing on screen belongs to it any more.
        private void ClearVehicleReadouts()
        {
            throttleSlider.value        = 0f;
            brakeSlider.value           = 0f;
            clutchSlider.value          = 0f;
            handbrakeSlider.value       = 0f;
            horizontalLeftSlider.value  = 0f;
            horizontalRightSlider.value = 0f;
            damageSlider.value          = 0f;

            absButton.targetGraphic.color      = disabledColor;
            tcsButton.targetGraphic.color      = disabledColor;
            escButton.targetGraphic.color      = disabledColor;
            aeroButton.targetGraphic.color     = disabledColor;
            airSteerButton.targetGraphic.color = disabledColor;
            arcadeButton.targetGraphic.color   = disabledColor;
            damageButton.targetGraphic.color   = disabledColor;

            if (turboBoostTitle != null)
            {
                turboBoostTitle.text   = "";
                turboBoostReadout.text = "";
            }

            _trailerHitchModule = null;
            _flipOverModule     = null;
            _absModule          = null;
            _tcsModule          = null;
            _escModule          = null;
            _aeroModule         = null;
            _arcadeModule       = null;
            _airSteerModule     = null;
            _prevVc             = null;
        }


        public void ToggleDamage()
        {
            if (_vc == null) return;
            DamageHandler damageHandler = _vc.GetComponent<DamageHandler>();
            if (damageHandler != null)
            {
                damageHandler.enabled = !damageHandler.enabled;
            }
        }


        public void RepairDamage()
        {
            if (_vc == null) return;
            DamageHandler damageHandler = _vc.GetComponent<DamageHandler>();
            if (damageHandler != null)
            {
                damageHandler.Repair();
            }
        }


        public void ToggleAero()
        {
            if (_aeroModule != null)
            {
                _aeroModule.state.lodIndex = -1;
                _aeroModule.ToggleState();
            }
        }


        public void ToggleABS()
        {
            if (_absModule != null)
            {
                _absModule.state.lodIndex = -1;
                _absModule.ToggleState();
            }
        }


        public void ToggleTCS()
        {
            if (_tcsModule != null)
            {
                _tcsModule.state.lodIndex = -1;
                _tcsModule.ToggleState();
            }
        }


        public void ToggleESC()
        {
            if (_escModule != null)
            {
                _escModule.state.lodIndex = -1;
                _escModule.ToggleState();
            }
        }


        public void ToggleArcade()
        {
            if (_arcadeModule != null)
            {
                _arcadeModule.ToggleState();
            }
        }


        public void ToggleAirSteer()
        {
            if (_airSteerModule != null)
            {
                _airSteerModule.ToggleState();
            }
        }


        public void ToggleHelpWindow()
        {
            helpWindow.SetActive(!helpWindow.activeInHierarchy);
            settingsWindow.SetActive(false);
            telemetryWindow.SetActive(false);
        }


        public void ToggleSettingsWindow()
        {
            settingsWindow.SetActive(!settingsWindow.activeInHierarchy);
            helpWindow.SetActive(false);
            telemetryWindow.SetActive(false);
        }


        public void ToggleTelemetryWindow()
        {
            telemetryWindow.SetActive(!telemetryWindow.activeInHierarchy);
            settingsWindow.SetActive(false);
            helpWindow.SetActive(false);
        }


        public void ResetScene()
        {
            Scene scene = SceneManager.GetActiveScene();

            // Scenes missing from Build Settings have index -1, which LoadScene rejects.
            if (scene.buildIndex < 0)
            {
                Debug.LogWarning($"Scene '{scene.name}' is not in Build Settings and can not be reloaded.", this);
                return;
            }

            SceneManager.LoadScene(scene.buildIndex);
        }
    }
}
