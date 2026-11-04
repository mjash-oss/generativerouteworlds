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
using System.Reflection;
using System.Text;
using NWH.Common.Vehicles;
using NWH.VehiclePhysics2.Powertrain.Wheel;
using UnityEngine;
using UnityEngine.UI;

#endregion

namespace NWH.VehiclePhysics2.Demo
{
    public class DemoTelemetry : MonoBehaviour
    {
        public Text textUI;
        private StringBuilder leftColumn = new StringBuilder(1024);
        private StringBuilder centerColumn = new StringBuilder(1024);
        private StringBuilder rightColumn = new StringBuilder(1024);
        private StringBuilder farRightColumn = new StringBuilder(1024);
        private VehicleController vc;
        private const int COLUMN_WIDTH = 46;
        private const int PROGRESS_BAR_WIDTH = 8;


        private void LateUpdate()
        {
            if (!textUI)
            {
                return;
            }

            if (Time.frameCount % 5 != 0)
            {
                return;
            }

            vc = Vehicle.ActiveVehicle as VehicleController;
            if (!vc)
            {
                textUI.text = "";
                return;
            }

            leftColumn.Clear();
            centerColumn.Clear();
            rightColumn.Clear();
            farRightColumn.Clear();

            // LEFT COLUMN: Inputs & Transmission
            BuildLeftColumn();

            // CENTER COLUMN: Engine & Powertrain
            BuildCenterColumn();

            // RIGHT COLUMNS: Left and Right Wheels
            BuildWheelColumns();

            // Combine columns into final layout
            textUI.text = CombineColumns();
        }


        private void BuildLeftColumn()
        {
            AddTitle(leftColumn, "INPUTS");
            PrintProperties(leftColumn, vc.input.states);

            AddSpace(leftColumn);
            AddTitle(leftColumn, "TRANSMISSION");
            PrintProperties(leftColumn, vc.powertrain.transmission);

            AddSpace(leftColumn);
            AddTitle(leftColumn, "STEERING");
            PrintProperties(leftColumn, vc.steering);
        }


        private void BuildCenterColumn()
        {
            AddTitle(centerColumn, "VEHICLE");
            PrintProperties(centerColumn, vc);

            AddSpace(centerColumn);
            AddTitle(centerColumn, "ENGINE");
            PrintProperties(centerColumn, vc.powertrain.engine);

            AddSpace(centerColumn);
            AddTitle(centerColumn, "FORCED INDUCTION");
            PrintProperties(centerColumn, vc.powertrain.engine.forcedInduction);

            AddSpace(centerColumn);
            AddTitle(centerColumn, "CLUTCH");
            PrintProperties(centerColumn, vc.powertrain.clutch);

            // Differentials
            if (vc.powertrain.differentials != null && vc.powertrain.differentials.Count > 0)
            {
                int diffIndex = 0;
                foreach (var diff in vc.powertrain.differentials)
                {
                    AddSpace(centerColumn);
                    AddTitle(centerColumn, $"DIFFERENTIAL {diffIndex}");
                    PrintProperties(centerColumn, diff);
                    diffIndex++;
                }
            }
        }


        private void BuildWheelColumns()
        {
            AddTitle(rightColumn, "LEFT WHEELS");
            AddTitle(farRightColumn, "RIGHT WHEELS");

            int axleIndex = 0;
            foreach (WheelGroup axle in vc.powertrain.wheelGroups)
            {
                // even index = left, odd index = right
                for (int i = 0; i < axle.Wheels.Count; i++)
                {
                    StringBuilder column = i % 2 == 0 ? rightColumn : farRightColumn;
                    var           w      = axle.wheels[i];
                    if (w == null || w.wheelController == null)
                    {
                        continue;
                    }

                    AddSubtitle(column, $"Axle {axleIndex} - {(i % 2 == 0 ? "L" : "R")}", '-');
                    PrintProperties(column, w);
                    PrintProperties(column, w.wheelController);
                    PrintProperties(column, w.wheelController.wheel);
                    PrintProperties(column, w.wheelController.spring);
                    PrintProperties(column, w.wheelController.damper);
                    AddSpace(column);
                }

                axleIndex++;
            }
        }


        // Attributed members per type. The member scan, not the value read, is the bulk of a refresh.
        private static readonly Dictionary<Type, (FieldInfo field, ShowInTelemetry attr)[]> fieldCache = new();

        private static readonly Dictionary<Type, (PropertyInfo property, ShowInTelemetry attr)[]> propertyCache = new();


        private static (FieldInfo field, ShowInTelemetry attr)[] GetTelemetryFields(Type type)
        {
            if (fieldCache.TryGetValue(type, out var cached))
            {
                return cached;
            }

            List<(FieldInfo field, ShowInTelemetry attr)> members = new();
            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic |
                                                       BindingFlags.GetField | BindingFlags.Instance))
            {
                if (!field.IsDefined(typeof(ShowInTelemetry), false)) continue;

                members.Add((field, field.GetCustomAttribute<ShowInTelemetry>()));
            }

            cached           = members.ToArray();
            fieldCache[type] = cached;
            return cached;
        }


        private static (PropertyInfo property, ShowInTelemetry attr)[] GetTelemetryProperties(Type type)
        {
            if (propertyCache.TryGetValue(type, out var cached))
            {
                return cached;
            }

            List<(PropertyInfo property, ShowInTelemetry attr)> members = new();
            foreach (PropertyInfo property in type.GetProperties(
                         BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (!property.IsDefined(typeof(ShowInTelemetry), false)) continue;
                if (!property.CanRead) continue;

                members.Add((property, property.GetCustomAttribute<ShowInTelemetry>()));
            }

            cached              = members.ToArray();
            propertyCache[type] = cached;
            return cached;
        }


        private void PrintProperties(StringBuilder sb, object obj, string prefix = "")
        {
            if (obj == null) return;

            Type type = obj.GetType();

            // Fields
            foreach ((FieldInfo field, ShowInTelemetry attr) in GetTelemetryFields(type))
            {
                try
                {
                    object value = field.GetValue(obj);
                    AddFieldLine(sb, prefix + field.Name, value, field.FieldType, attr);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"DemoTelemetry: Failed to get field {field.Name}: {e.Message}");
                    AddLine(sb, prefix + field.Name, "", "ERROR");
                }
            }

            // Properties
            foreach ((PropertyInfo property, ShowInTelemetry attr) in GetTelemetryProperties(type))
            {
                try
                {
                    object value = property.GetValue(obj, null);
                    AddFieldLine(sb, property.Name, value, property.PropertyType, attr);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"DemoTelemetry: Failed to get property {property.Name}: {e.Message}");
                    AddLine(sb, property.Name, "", "ERROR");
                }
            }
        }


        private void AddFieldLine(StringBuilder sb, string name, object value, Type type, ShowInTelemetry attr)
        {
            if (value == null)
            {
                AddLine(sb, name, "", "null");
                return;
            }

            // Handle Vector2
            if (type == typeof(Vector2))
            {
                Vector2 vec = (Vector2)value;
                string unit = !string.IsNullOrEmpty(attr?.Unit) ? $" {attr.Unit}" : "";

                // Add progress bars if min/max are defined
                string barX = "";
                string barY = "";
                if (attr != null && !float.IsNaN(attr.Min) && !float.IsNaN(attr.Max))
                {
                    barX = CreateProgressBar(vec.x, attr.Min, attr.Max);
                    barY = CreateProgressBar(vec.y, attr.Min, attr.Max);
                }

                AddLine(sb, name + ".X", barX, vec.x.ToString("0.00") + unit);
                AddLine(sb, name + ".Y", barY, vec.y.ToString("0.00") + unit);
                return;
            }

            // Handle Vector3
            if (type == typeof(Vector3))
            {
                Vector3 vec = (Vector3)value;
                string unit = !string.IsNullOrEmpty(attr?.Unit) ? $" {attr.Unit}" : "";

                // Add progress bars if min/max are defined
                string barX = "";
                string barY = "";
                string barZ = "";
                if (attr != null && !float.IsNaN(attr.Min) && !float.IsNaN(attr.Max))
                {
                    barX = CreateProgressBar(vec.x, attr.Min, attr.Max);
                    barY = CreateProgressBar(vec.y, attr.Min, attr.Max);
                    barZ = CreateProgressBar(vec.z, attr.Min, attr.Max);
                }

                AddLine(sb, name + ".X", barX, vec.x.ToString("0.00") + unit);
                AddLine(sb, name + ".Y", barY, vec.y.ToString("0.00") + unit);
                AddLine(sb, name + ".Z", barZ, vec.z.ToString("0.00") + unit);
                return;
            }

            // Determine format string
            string format = attr?.Format ?? (type == typeof(float) || type == typeof(double) ? "0.00" : null);

            // Format value
            string valueStr;
            string progressBar = "";
            if (type == typeof(float))
            {
                float floatValue = (float)value;
                valueStr = floatValue.ToString(format ?? "0.00");

                // Add progress bar if min/max are defined
                if (attr != null && !float.IsNaN(attr.Min) && !float.IsNaN(attr.Max))
                {
                    progressBar = CreateProgressBar(floatValue, attr.Min, attr.Max);
                }
            }
            else if (type == typeof(double))
            {
                valueStr = ((double)value).ToString(format ?? "0.00");
            }
            else if (type == typeof(int))
            {
                valueStr = value.ToString();
            }
            else if (type == typeof(bool))
            {
                valueStr = (bool)value ? "ON" : "off";
            }
            else
            {
                valueStr = value.ToString();
            }

            // Add unit if specified
            if (!string.IsNullOrEmpty(attr?.Unit))
            {
                valueStr = $"{valueStr} {attr.Unit}";
            }

            AddLine(sb, name, progressBar, valueStr);
        }


        private string CreateProgressBar(float value, float min, float max)
        {
            float normalized = Mathf.Clamp01((value - min) / (max - min));
            int filledChars = Mathf.RoundToInt(normalized * PROGRESS_BAR_WIDTH);
            int emptyChars = PROGRESS_BAR_WIDTH - filledChars;

            return "[" + new string('|', filledChars) + new string('.', emptyChars) + "]";
        }


        private void AddLine(StringBuilder sb, string name, string progressBar = "", string value = "")
        {
            name = Truncate(ChangeCase(name), 15);
            progressBar = progressBar.PadRight(10); // Progress bar is always 10 chars or empty
            value = Truncate(value, 15);
            sb.AppendFormat("{0,-17} {1,-10} {2,17}\n", name, progressBar, value);
        }


        private void AddTitle(StringBuilder sb, string title)
        {
            sb.Append("\n");
            sb.Append(CenterString(title, COLUMN_WIDTH, '='));
            sb.Append("\n");
        }


        private void AddSubtitle(StringBuilder sb, string subtitle, char filler = '-')
        {
            sb.Append(CenterString(subtitle, COLUMN_WIDTH, filler));
            sb.Append("\n");
        }


        private void AddSpace(StringBuilder sb)
        {
            sb.Append("\n");
        }


        private string CombineColumns()
        {
            string[] leftLines = leftColumn.ToString().Split('\n');
            string[] centerLines = centerColumn.ToString().Split('\n');
            string[] rightLines = rightColumn.ToString().Split('\n');
            string[] farRightLines = farRightColumn.ToString().Split('\n');

            int maxLines = Mathf.Max(leftLines.Length, centerLines.Length, rightLines.Length, farRightLines.Length);
            StringBuilder result = new StringBuilder(maxLines * (COLUMN_WIDTH * 4 + 15));

            for (int i = 0; i < maxLines; i++)
            {
                string left = i < leftLines.Length ? leftLines[i] : "";
                string center = i < centerLines.Length ? centerLines[i] : "";
                string right = i < rightLines.Length ? rightLines[i] : "";
                string farRight = i < farRightLines.Length ? farRightLines[i] : "";

                left = PadRight(left, COLUMN_WIDTH);
                center = PadRight(center, COLUMN_WIDTH);
                right = PadRight(right, COLUMN_WIDTH);
                farRight = PadRight(farRight, COLUMN_WIDTH);

                result.Append(left);
                result.Append(" | ");
                result.Append(center);
                result.Append(" | ");
                result.Append(right);
                result.Append(" | ");
                result.Append(farRight);
                result.Append("\n");
            }

            return result.ToString();
        }


        private string PadRight(string str, int totalWidth)
        {
            if (str.Length >= totalWidth) return str;
            return str + new string(' ', totalWidth - str.Length);
        }


        private string CenterString(string stringToCenter, int totalLength, char filler)
        {
            int padding = (totalLength - stringToCenter.Length) / 2;
            return stringToCenter.PadLeft(padding + stringToCenter.Length, filler)
                                 .PadRight(totalLength, filler);
        }


        private string Truncate(string value, int maxChars)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Length <= maxChars ? value : value.Substring(0, maxChars - 2) + "..";
        }


        private static string ChangeCase(string str)
        {
            if (string.IsNullOrEmpty(str)) return "";
            if (str.Length > 1) return char.ToUpper(str[0]) + str.Substring(1);
            return str.ToUpper();
        }
    }
}
