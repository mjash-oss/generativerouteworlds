<img src="media/inspectors/WheelController.Wheel.png" class="align-center"
data-query="?500" width="500" alt="Wheel Controller 3D" />

<div style="text-align: center;">

**Wheel Controller 3D is a complete alternative to Unity's built-in WheelCollider, offering realistic vehicle behavior, full customization, and true 3D ground detection.**

</div>

<div style="text-align: center;">

This asset is a part of <a href="https://assetstore.unity.com/lists/nwh-physics-world-272208">NWH Physics World</a> - a collection of inter-compatible vehicle simulation assets.

</div>

<div style="text-align: center;">

<a href="manual/WheelController.md">Setup Guide</a> - <a href="https://discord.gg/ubFBbM8">Discord</a> - <a href="mailto:nwhcoding@gmail.com">Email</a> - <a href="https://forum.unity.com/threads/wheel-controller-3d.441618/">Unity Forum</a> - <a href="https://www.youtube.com/channel/UCwCAOrg65OZT6GJ340i_Ksw">YouTube</a>

</div>

<div style="text-align: center;">

<a href="https://assetstore.unity.com/packages/tools/physics/wheel-controller-3d-74512?aid=1011ljhgE">Get Wheel Controller 3D on Unity Asset Store</a>

</div>

------------------------------------------------------------------------

## Key Features

- **3D Ground Detection** - Wheel has width and length, not just a single point. Ground detection occurs over the entire bottom half of the wheel for realistic behavior on curbs, rocks, and uneven terrain.
- **Familiar API** - Almost identical to Unity's WheelCollider API, making it easy to swap and integrate with existing projects.
- **Advanced Friction Model** - Modified Pacejka friction model with preset system using ScriptableObjects for easy surface switching.
- **Fully Customizable** - Adjust spring, damper, friction curves, geometry, camber, caster, rim offset, and more through custom inspectors.
- **High Performance** - Optimized with multi-threading support. Typically 0.03ms CPU time per wheel.
- **Runtime Adjustable** - All parameters can be modified at runtime for dynamic vehicle behavior.
- **Dual-Speed Dampers** - Realistic shock absorbers with separate slow/fast bump and rebound settings for precise suspension tuning.
- **Progressive Springs** - Configurable spring progressiveness for comfort, balanced, or racing setups.
- **Handles Visuals** - Automatically manages wheel rotation, position, steering angle, and camber.
- **Unity 6000 Compatible** - Fully tested with Unity 6000 and URP.
- **Full C# Source Code** - Complete source code included for maximum flexibility.

## What's Different from Unity WheelCollider?

Wheel Controller 3D improves upon Unity's WheelCollider with:

- **True 3D contact detection** instead of a single raycast point
- **Realistic handling on complex geometry** (curbs, rocks, uneven terrain)
- **No more "stick wheels"** that unrealistically climb vertical surfaces
- **Adjustable wheel width** that affects ground contact
- **Dual-speed damper system** for realistic shock absorber behavior
- **Progressive spring curves** for racing/comfort tuning
- **Better integration** with NWH Vehicle Physics 2 and other NWH assets

## Physics Features

- **Suspension System** with spring and damper simulation
  - Adjustable spring force and length with progressive spring curves
  - Dual-speed bump and rebound dampers (slow/fast coefficients)
  - Division velocities for smooth damper transitions
  - Fully physics-based with realistic compression and rebound behavior
- **Friction System** powered by Pacejka Magic Formula
  - FrictionPreset ScriptableObjects with BCDE parameters
  - Easy surface switching (dry, wet, gravel, ice, racing slicks)
  - Load-sensitive grip modeling
  - Separate longitudinal and lateral friction curves
- **Ground Detection** with two modes:
  - Sphere Cast: Fast single-cast mode (~0.02ms per wheel)
  - Multicast: High-accuracy mode with multiple detection points (~0.03-0.05ms)
- **Geometry Adjustments**
  - Camber angle with optional camber curves
  - Rim offset for track width adjustment
  - Caster and toe through Transform rotation
  - Rolling resistance simulation

## Documentation

- **[Setup Guide](manual/WheelController.md)** - Complete step-by-step setup instructions
  - Vehicle model setup
  - Adding wheel controllers
  - Suspension configuration
  - Friction preset system
- **[Friction Presets](manual/FrictionPreset.md)** - Understanding and creating friction presets
- **[FAQ](manual/FAQ.md)** - Frequently asked questions
- **[Troubleshooting](manual/Troubleshooting.md)** - Common issues and solutions
- **[Demos](manual/Demos.md)** - Example scenes and vehicles
- **[Changelog](manual/Changelog.md)** - Version history and updates
- **API Documentation** - Complete API reference available in the navigation menu

## Quick Start

1. Import Wheel Controller 3D from Package Manager
2. Add a Rigidbody to your vehicle model
3. Create empty GameObjects at wheel positions
4. Add WheelController components to these objects
5. Parent your wheel meshes to the Rotating Container
6. Add the CarController script (or use with NWH Vehicle Physics 2)
7. Adjust suspension and friction settings
8. Press Play!

For detailed instructions, see the [Setup Guide](manual/WheelController.md).

## Use Cases

Perfect for a wide variety of vehicles:

- **Cars** - sedans, sports cars, supercars, racing cars
- **Trucks** - pickups, delivery trucks, semi-trucks
- **Off-Road Vehicles** - SUVs, ATVs, monster trucks, rock crawlers
- **Motorcycles** - street bikes, dirt bikes, choppers
- **Tanks** - tracked vehicles with multiple wheels
- **Multi-Axle Vehicles** - 6x6, 8x8 configurations
- **Custom Vehicles** - any wheeled vehicle type

## Included with NWH Vehicle Physics 2

Wheel Controller 3D is included in [NWH Vehicle Physics 2](https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-2-166252), a complete vehicle simulation package with powertrain, sound, effects, modules, and more.

## Other NWH Assets

- **NWH Vehicle Physics 2** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-2-166252) | [Documentation](https://nwhcoding.com/VehiclePhysics/)) - Complete vehicle simulation (includes WC3D)
- **NWH Dynamic Water Physics 2** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/dynamic-water-physics-2-147990) | [Documentation](https://nwhcoding.com/DynamicWaterPhysics/)) - Water interaction and boat physics
- **NWH Aerodynamics** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/nwh-aerodynamics-193240) | [Documentation](https://nwhcoding.com/Aerodynamics/)) - Flight simulation and aerodynamics
- **NWH Common** ([Documentation](https://nwhcoding.com/Common/)) - Shared utilities and components

## Requirements

- **Unity 6000.0.80f1 or newer**
- **Universal Render Pipeline 17.0.3** is a declared package dependency. The runtime physics
  code is not conceptually tied to a render pipeline, but the distributed package resolves URP.
- Works as standalone asset or with NWH Vehicle Physics 2

## Support

For questions, problems, or suggestions:
- **Email**: [nwhcoding@gmail.com](mailto:nwhcoding@gmail.com)
- **Discord**: [https://discord.gg/ubFBbM8](https://discord.gg/ubFBbM8)
- **Forum**: [Unity Forum Thread](https://forum.unity.com/threads/wheel-controller-3d.441618/)

Basic support is included with the asset. We typically respond within a few hours.

## Contents

- Manual
  - Getting Started
    - [About](manual/index.md)
    - [Quick Start](manual/QuickStart.md)
    - [Demos](manual/Demos.md)
    - [Importing](manual/Importing.md)
  - Wheel Controller
    - [WheelController](manual/WheelController.md)
    - [WheelControllerManager](manual/WheelControllerManager.md)
    - [Fixing Model Rotation](manual/FixingModelRotation.md)
    - [FrictionPreset](manual/FrictionPreset.md)
    - [CarController](manual/CarController.md)
  - Input
    - [Input Overview](manual/Input.md)
  - Setup & Configuration
    - [Setup](manual/Setup.md)
    - [Render Pipelines](manual/RenderPipelines.md)
  - [FAQ](manual/FAQ.md)
  - [Troubleshooting](manual/Troubleshooting.md)
  - [Upgrading](manual/UpgradeNotes.md)
  - [Changelog](manual/Changelog.md)
  - [Support](manual/Support.md)
  - [Scripting Reference](manual/ScriptingReference.md)
- [API Documentation](https://nwhcoding.com/WheelController3D/api/)

Online documentation: https://nwhcoding.com/WheelController3D/
