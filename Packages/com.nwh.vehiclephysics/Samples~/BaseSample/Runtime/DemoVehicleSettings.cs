// ╔════════════════════════════════════════════════════════════════╗
// ║    Copyright © 2025 NWH Coding d.o.o.  All rights reserved.    ║
// ║    Licensed under Unity Asset Store Terms of Service:          ║
// ║        https://unity.com/legal/as-terms                        ║
// ║    Use permitted only in compliance with the License.          ║
// ║    Distributed "AS IS", without warranty of any kind.          ║
// ╚════════════════════════════════════════════════════════════════╝

#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NWH.Common.SceneManagement;
using NWH.Common.Vehicles;
using NWH.VehiclePhysics2.Powertrain.Wheel;
using NWH.WheelController3D;
using UnityEngine;
using UnityEngine.UI;

#endregion

namespace NWH.VehiclePhysics2.Demo
{
    public class DemoVehicleSettings : MonoBehaviour
    {
        [NonSerialized]
        public  List<Setting> settingList = new();
        public  GameObject    settingPrefab;
        private Font          font;


        private void Start()
        {
            font = Resources.Load<Font>("NWH/Fonts/Inconsolata/Inconsolata-Regular");

            if (!VehicleChanger.Instance)
            {
                Debug.LogError("DemoVehicleSettings requires VehicleChanger in the scene to work.");
                return;
            }

            VehicleChanger.Instance.onVehicleChanged.AddListener(HandleVehicleChange);

            Redraw();
        }


        private void OnDestroy()
        {
            if (VehicleChanger.Instance)
            {
                VehicleChanger.Instance.onVehicleChanged.RemoveListener(HandleVehicleChange);
            }
        }


        private void Update()
        {
            if (!VehicleChanger.Instance || !Vehicle.ActiveVehicle)
            {
                return;
            }

            foreach (Setting setting in settingList)
            {
                if (setting.valueField)
                {
                    setting.valueField.text = setting.field.GetValue(setting.obj).ToString();
                }
            }
        }


        private void HandleVehicleChange()
        {
            Clear();

            if (!VehicleChanger.Instance || !Vehicle.ActiveVehicle)
            {
                return;
            }

            Redraw();
        }


        private void Redraw()
        {
            VehicleController vc = Vehicle.ActiveVehicle as VehicleController;
            if (!vc)
            {
                return;
            }

            AddTitle("==== CONTROL ====");

            AddTitle("Steering");
            AddSettings(vc.steering);

            AddTitle("Input");
            AddSettings(vc.input);

            AddTitle("Brakes");
            AddSettings(vc.brakes);

            AddTitle("==== POWERTRAIN ====");

            AddTitle("Engine");
            AddSettings(vc.powertrain.engine);

            AddTitle("Engine.ForcedInduction");
            AddSettings(vc.powertrain.engine.forcedInduction);

            AddTitle("Clutch");
            AddSettings(vc.powertrain.clutch);

            AddTitle("Transmission");
            AddSettings(vc.powertrain.transmission);

            AddTitle("Differentials");
            for (int i = 0; i < vc.powertrain.differentials.Count; i++)
            {
                AddSettings(vc.powertrain.differentials[i]);
            }

            // Display axles
            for (int i = 0; i < vc.powertrain.wheelGroups.Count; i++)
            {
                WheelGroup axle = vc.powertrain.wheelGroups[i];

                AddTitle("Axle " + i);
                AddSettings(axle);

                if (axle.Wheels.Count == 1)
                {
                    AddTitle("Wheel, Axle " + i, true);
                    WheelController wheelController = axle.Wheels[0].wheelController;
                    AddSettings(wheelController);
                }
                else if (axle.Wheels.Count == 2)
                {
                    AddTitle("Left Wheel, Axle " + i, true);
                    WheelController leftWheelController = axle.wheels[0].wheelController;
                    AddSettings(leftWheelController);

                    AddTitle("Right Wheel, Axle " + i, true);
                    WheelController rightWheelController = axle.wheels[1].wheelController;
                    AddSettings(rightWheelController);
                }
            }

            // Display modules
            AddTitle("Modules:");

            for (int i = 0; i < vc.moduleManager.Components.Count; i++)
            {
                AddTitle(vc.moduleManager.Components[i].GetType().Name);
                AddSettings(vc.moduleManager.Components[i]);
            }
        }


        public void Clear()
        {
            foreach (Setting setting in settingList)
            {
                Destroy(setting.settingObject);
            }

            settingList.Clear();
        }


        private void AddSettings(object obj)
        {
            foreach (FieldInfo field in obj.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                                BindingFlags.GetField |
                                                                BindingFlags.GetProperty | BindingFlags.Instance))
            {
                if (!field.IsDefined(typeof(ShowInSettings), false))
                {
                    continue;
                }

                AddSetting(field, obj);
            }
        }


        public void AddTitle(string text, bool subtitle = false)
        {
            GameObject title = new()
            {
                name = text,
            };
            Text titleText = title.AddComponent<Text>();
            titleText.font      = font;
            titleText.text      = text;
            titleText.fontSize  = 15;
            titleText.alignment = TextAnchor.MiddleLeft;
            if (!subtitle)
            {
                titleText.fontStyle = FontStyle.Bold;
            }

            title.transform.SetParent(gameObject.transform, false);
            RectTransform titleRT = title.GetComponent<RectTransform>();
            titleRT.sizeDelta = new Vector2(260, 25);
            titleRT.anchorMin = new Vector2(0,   1);
            titleRT.anchorMax = new Vector2(0,   1);
            settingList.Add(new Setting { settingObject = title, });
        }


        private void AddSetting(FieldInfo field, object obj)
        {
            Setting setting = new()
            {
                field         = field,
                obj           = obj,
                settingObject = Instantiate(settingPrefab, gameObject.transform, false),
            };
            setting.settingObject.name = field.Name + "Setting";
            setting.nameField          = setting.settingObject.transform.GetChild(1).GetComponent<Text>();
            setting.valueField         = setting.settingObject.transform.GetChild(2).GetComponent<Text>();
            setting.leftButton         = setting.settingObject.transform.GetChild(3).GetComponent<Button>();
            setting.rightButton        = setting.settingObject.transform.GetChild(4).GetComponent<Button>();

            setting.nameField.text = field.Name;

            ShowInSettings attribute = field.GetCustomAttributes(typeof(ShowInSettings), false).Cast<ShowInSettings>()
                                            .FirstOrDefault();
            if (attribute == null)
            {
                return;
            }

            if (attribute.name != null)
            {
                setting.nameField.text = attribute.name;
            }

            if (field.FieldType == typeof(float))
            {
                setting.valueField.text = ((float)field.GetValue(obj)).ToString("0.00");
                setting.min             = attribute.min;
                setting.max             = attribute.max;
                setting.step            = attribute.step;

                setting.leftButton.onClick.AddListener(() => { IncrementFloat(setting,  false); });
                setting.rightButton.onClick.AddListener(() => { IncrementFloat(setting, true); });
            }
            else if (field.FieldType == typeof(int))
            {
                setting.valueField.text = field.GetValue(obj).ToString();
                setting.min             = (int)attribute.min;
                setting.max             = (int)attribute.max;
                setting.step            = (int)attribute.step;

                setting.leftButton.onClick.AddListener(() => { IncrementInt(setting,  false); });
                setting.rightButton.onClick.AddListener(() => { IncrementInt(setting, true); });
            }
            else if (field.FieldType == typeof(bool))
            {
                setting.valueField.text = field.GetValue(obj).ToString();

                setting.leftButton.onClick.AddListener(() => { ToggleBool(setting); });
                setting.rightButton.onClick.AddListener(() => { ToggleBool(setting); });
            }
            else if (field.FieldType.IsEnum)
            {
                Type enumType = field.FieldType;
                setting.min  = 0;
                setting.max  = enumType.GetFields(BindingFlags.Public | BindingFlags.Static).Length - 1;
                setting.step = 1;

                setting.leftButton.onClick.AddListener(() => { IncrementEnum(setting,  false); });
                setting.rightButton.onClick.AddListener(() => { IncrementEnum(setting, true); });
            }

            settingList.Add(setting);
        }


        public void IncrementEnum(Setting setting, bool increment)
        {
            float currentValue = (int)setting.field.GetValue(setting.obj);
            currentValue += (int)setting.step * (increment ? 1 : -1);
            if (currentValue < 0)
            {
                currentValue = (int)setting.max;
            }
            else if (currentValue > setting.max)
            {
                currentValue = 0;
            }

            object value = currentValue;
            value = Enum.Parse(setting.field.FieldType, value.ToString());
            setting.field.SetValue(setting.obj, value);
        }


        public void ToggleBool(Setting setting)
        {
            bool currentValue = (bool)setting.field.GetValue(setting.obj);
            currentValue = !currentValue;
            setting.field.SetValue(setting.obj, currentValue);
        }


        public void IncrementFloat(Setting setting, bool increment)
        {
            float currentValue = (float)setting.field.GetValue(setting.obj);
            currentValue = Mathf.Clamp(currentValue + setting.step * (increment ? 1f : -1f), setting.min, setting.max);
            setting.field.SetValue(setting.obj, currentValue);
        }


        public void IncrementInt(Setting setting, bool increment)
        {
            // Must stay int the whole way, SetValue will not unbox a float into an int field.
            int currentValue = (int)setting.field.GetValue(setting.obj);
            currentValue = Mathf.Clamp(currentValue + (int)setting.step * (increment ? 1 : -1), (int)setting.min,
                                       (int)setting.max);
            setting.field.SetValue(setting.obj, currentValue);
        }


        public class Setting
        {
            public FieldInfo  field;
            public Button     leftButton;
            public float      max;
            public float      min;
            public Text       nameField;
            public object     obj;
            public Button     rightButton;
            public GameObject settingObject;
            public float      step;
            public Text       valueField;
        }
    }
}
