# NWH Common

<div style="text-align: center;">

**Shared utilities and components used across all NWH packages.**

</div>

<div style="text-align: center;">

This package provides foundational systems for <a href="https://assetstore.unity.com/lists/nwh-physics-world-272208">NWH Physics World</a> - a collection of inter-compatible vehicle simulation assets.

</div>

------------------------------------------------------------------------

## Overview

NWH Common is the foundation package used by all NWH physics assets. It provides:

- **Input System** - Flexible provider-based input architecture
- **Camera System** - Camera management and control
- **NUI Framework** - Custom editor GUI framework
- **Utilities** - Math, geometry, and conversion utilities
- **Center of Mass** - Rigidbody CoM and inertia control
- **Shifting Origin** - Large world support

## Used By

NWH Common is automatically included with:

- **NWH Vehicle Physics 2** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-2-166252) | [Documentation](https://nwhcoding.com/VehiclePhysics/)) - Complete vehicle simulation
- **NWH Dynamic Water Physics 2** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/dynamic-water-physics-2-147990) | [Documentation](https://nwhcoding.com/DynamicWaterPhysics/)) - Water interaction and boat physics
- **NWH Aerodynamics** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/nwh-aerodynamics-193240) | [Documentation](https://nwhcoding.com/Aerodynamics/)) - Flight simulation and aerodynamics
- **Wheel Controller 3D** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/wheel-controller-3d-74512) | [Documentation](https://nwhcoding.com/WheelController3D/)) - Advanced wheel physics

## Key Features

- **Provider Pattern Input** - Abstracted input supporting Unity Input Manager, Input System,
  mobile UI, and custom providers
- **Camera Management** - Easy multi-camera switching and control
- **Custom Editors** - Consistent, professional inspector UI across all NWH assets
- **Math Utilities** - Optimized physics and geometry calculations
- **Large World Support** - Shifting origin for maps exceeding 1000m
- **Unity 6 Package** - Requires Unity `6000.0.80f1` or newer

## Documentation

**Manual**:
- [Input System](manual/Input.md) - Flexible input provider architecture
- [Camera System](manual/Cameras.md) - Camera management and control
- [Vehicle Changer](manual/VehicleChanger.md) - Switching between vehicles, and character enter/exit
- [Variable Center of Mass](manual/VariableCenterOfMass.md) - Rigidbody CoM adjustment
- [Utilities](manual/Utilities.md) - Math, geometry, and conversion helpers
- [NUI Framework](manual/NUI.md) - Custom editor framework
- [Shifting Origin](manual/ShiftingOrigin.md) - Large world support
- [Changelog](manual/Changelog.md) - Version history
- [Upgrade Notes](manual/UpgradeNotes.md) - Compatibility and migration guidance

**Reference**:
- API Documentation - Complete API reference available in the navigation menu

## Requirements

- **Unity `6000.0.80f1` or newer**
- **Input System `1.11.2`**
- **Universal Render Pipeline `17.0.3`**

URP is a hard dependency. `Settings/URP` ships outside `Samples~`, so its pipeline assets are always
imported and cannot be deserialized without URP present. This does not force a project onto URP; the
assets only have to be loadable. The other NWH packages pick URP up through their dependency on
Common.

NWH Aerodynamics 14.3.0 and Dynamic Water Physics UPM 14.3.0 declare an exact dependency on
NWH Common 14.3.0. Keep the three packages on that coordinated release set.

## Architecture

NWH Common uses several design patterns:

- **Provider Pattern** - Input abstraction for flexible input sources
- **Static Provider Registry** - Provider components register in `InputProvider.Instances`
  during `Awake()` and remain registered until destroyed
- **Observer Pattern** - LOD system for performance optimization
- **Strategy Pattern** - Pluggable input providers

## Support

For questions, problems, or suggestions:
- **Email**: [nwhcoding@gmail.com](mailto:nwhcoding@gmail.com)
- **Discord**: [https://discord.gg/ubFBbM8](https://discord.gg/ubFBbM8)

This package is automatically installed and updated with NWH physics assets.

## Contents

- Core Systems
  - [Input System](manual/Input.md)
  - [Camera System](manual/Cameras.md)
  - [Vehicle Changer](manual/VehicleChanger.md)
  - [NUI Framework](manual/NUI.md)
- Physics & Transform
  - [Variable Center of Mass](manual/VariableCenterOfMass.md)
  - [Shifting Origin](manual/ShiftingOrigin.md)
- Utilities
  - [Utilities Overview](manual/Utilities.md)
- [Upgrading](manual/UpgradeNotes.md)
- [Changelog](manual/Changelog.md)
- [API Documentation](https://nwhcoding.com/Common/api/)

Online documentation: https://nwhcoding.com/Common/
