<img src="media/20200408-091620.png" class="align-center"
alt="20200408-091620.png" />

<div style="text-align: center;">

NWH Vehicle Physics 2 is a complete vehicle simulation package for
Unity game engine. Realistic, easy to use and highly customizable.

</div>

<div style="text-align: center;">

<a href="manual/Demos.md">Demos</a> - <a href="manual/VehicleController.md">Documentation</a> -
<a href="https://discord.gg/ubFBbM8">Discord</a> - E-<a href="mailto:nwhcoding@gmail.com">mail</a> -
<a href="https://forum.unity.com/threads/nwh-vehicle-physics-2.863188/">Forum</a> - <a href="https://www.youtube.com/channel/UCwCAOrg65OZT6GJ340i_Ksw">YouTube</a>

</div>

<div style="text-align: center;">

<a href="https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-2-166252?aid=1011ljhgE">Get NWH Vehicle Physics 2 on Unity Asset
Store.</a>

</div>

<div style="text-align: center;">

This asset is a part of NWH Physics
<a href="https://assetstore.unity.com/lists/nwh-physics-world-272208">World</a> - a
collection of inter-compatible vehicle simulation assets.

</div>

## Main Features

- **Easy and fast setup** using the *VehicleSetupWizard*, with automatic
  loading of defaults and a validation system to warn developers about
  setup issues.
- **Modular** vehicle architecture. Enable or disable vehicle parts as
  needed, manually or through the built-in LOD system.
- **Powertrain solver** with excellent performance, stability, and
  physical accuracy.
- All vehicle aspects are **adjustable at runtime** - including
  suspension, friction, gearing, powertrain, etc.
- **External module system** to add or remove functionality as needed.
  Modules are easy to write and can modify almost any part of vehicle
  behavior.
- **Wheel Controller 3D**
  (<https://assetstore.unity.com/packages/tools/physics/wheel-controller-3d-74512>)
  is included and used by default. It offers ground detection along the
  whole bottom half of the wheel, high customizability, and an advanced
  friction model.
- **Per-wheel surface detection** for different friction curves, sounds,
  and effects for each surface.
- Easily extendible, provider-based **input system** with shipped providers for
  Unity's Input Manager, Input System, mobile controls, and the optional
  DirectInput FFB sample.
- **Custom editors** for all scripts, built with the shared NUI editor framework.
- Optional **multiplayer** samples for Photon Unity Networking 2 and Mirror.
- Highly optimized code for both **desktop and mobile devices**.
- Everything seen in the demos is included in the package.
- **Full C# source code included**.

## Physics Features

- Model based on inertia, torque, and angular velocity ensures realistic
  behavior in all conditions.
- Flexible component-based powertrain system.
- **Engine** with adjustable power curve, losses, rev limiter, forced
  induction (turbocharger or supercharger), and simulated fuel
  consumption (module). Engine can be stalled. Supports ICE and electric
  engines/motors.
- **Clutch** can be manual or automatic, with adjustable slip torque and
  engagement. Releasing the clutch too fast will stall the engine.
- **Transmission** can be Automatic, Automatic Sequential, Manual, CVT,
  or External. Realistic gear ratios with adjustable shifting behavior
  suitable for any vehicle type. Shift duration, variable shift points,
  incline effect, etc., are all adjustable at runtime. Supports
  unlimited number of forward and reverse gears.
- **Differentials** - Open, Locked, LSD, or Torsen. Any number and
  configuration of differentials is possible, including FWD, RWD, AWD,
  6x6, 8x8, etc.
- **Wheels** and **Suspension** handled by WheelController3D, providing
  3D ground detection and high adjustability. Spring and damper curves
  with bump and rebound damping, adjustable spring curves for
  progressive suspension, camber, anti-squat geometry, rim offset,
  inertia, drag, surface friction presets using modified Pacejka or
  completely custom curves, individually adjustable longitudinal and
  lateral friction, load/grip curve, adjustable ground detection
  resolution, etc.
- **Axles** - each axle can have one or more wheels. Each axle has
  adjustable steering (steer coefficient, Ackerman, toe angle),
  adjustable brake and handbrake strength, caster, and camber angles.
  Solid axles are supported.

## Effects

- **Damage** affects vehicle performance and handling. Optimized
  queue-based mesh deformation that spreads processing over multiple
  frames.
- **Sound** system with master settings, AudioMixer and 15 different
  sound effects. AudioSources are set up automatically at runtime and no
  manual setup is required.
- Persistent, surface dependent, procedural mesh **skidmarks**.
- Vehicle lights with low beam, high beam, tail and brake lights and
  blinkers supported. Can be used with any number of lights of any type
  and/or emissive materials.
- Surface **particle effects** that are set up automatically and depend
  on the surface type.
- Exhaust smoke and exhaust flames.

## Documentation

Explore detailed documentation for each system:

- [Sound System](manual/VehicleController.md#manual-sound-manager) - Audio configuration and sound components
- [Camera System](manual/Common.md#common-changing-cameras) - Vehicle camera setup and controls
- [Powertrain](manual/VehicleController.md#manual-powertrain) - Engine, transmission, and drivetrain
- [Effects](manual/VehicleController.md#manual-effects) - Visual and audio effects
- [Input System](manual/VehicleController.md#manual-input) - Input configuration and bindings
- [Ground Detection](manual/VehicleController.md#manual-ground-detection) - Surface detection and friction
- [Damage System](manual/VehicleController.md#manual-damage) - Vehicle damage and deformation
- [Multiplayer](manual/Multiplayer.md) - Networking support
- [Setup Wizard](manual/VehicleSetupWizard.md) - Quick vehicle setup guide
- [FAQ](manual/FAQ.md) - Frequently asked questions
- [Troubleshooting](manual/Troubleshooting.md) - Common issues and solutions
- API Documentation - Complete API reference available in the navigation menu

> **Note:** Input System, Camera System, and other shared utilities are part of **[NWH Common](https://nwhcoding.com/Common/)** - see the [Common documentation](https://nwhcoding.com/Common/) for detailed information about these systems.

## Modules

- **External module system** makes adding extra functionality to the
  fast and easy, with the code being similar to that of a typical
  MonoBehavior with familiar functions such as Update() and
  FixedUpdate().
- Following modules are included, with more to come:
  - [ABS](manual/VehicleController.md#manual-abs) - Anti-lock braking system
  - [Aerodynamics](manual/VehicleController.md#manual-aerodynamics) - Drag and downforce simulation
  - [Arcade](manual/VehicleController.md#manual-arcade-assistance) - Arcade-style vehicle handling
  - [Cruise Control](manual/VehicleController.md#manual-cruise-control) - Automated speed control
  - [ESC](manual/VehicleController.md#manual-esc) - Electronic stability control
  - [Flip Over](manual/VehicleController.md#manual-flip-over) - Vehicle flip recovery
  - [Fuel](manual/VehicleController.md#manual-fuel) - Fuel consumption simulation
  - [Metrics](manual/VehicleController.md#manual-metrics) - Performance metrics tracking
  - [NOS (boost)](manual/VehicleController.md#manual-nos) - Nitrous oxide boost system
  - [Rigging](manual/VehicleController.md#manual-rigging) - Vehicle rigging and animation
  - [Speed Limiter](manual/VehicleController.md#manual-speed-limiter) - Maximum speed limiting
  - [TCS](manual/VehicleController.md#manual-traction-control) - Traction control system
  - [Trailer](manual/VehicleController.md#manual-trailer-module) - Trailer attachment system
  - [Trailer Hitch](manual/VehicleController.md#manual-trailer-hitch) - Trailer hitching mechanism

[View all modules documentation](manual/VehicleController.md#manual-module-manager)

## Compatibility

Officially compatible with:

- [Complete Terrain Shader](https://assetstore.unity.com/packages/tools/terrain/complete-terrain-shader-58068)
- [IK Driver Vehicle Controller](https://assetstore.unity.com/packages/tools/animation/driver-ik-vehicle-controller-172673)
- [Mirror](https://mirror-networking.com/) - Multiplayer networking
- [Photon Unity Networking 2](https://www.photonengine.com/pun) - Multiplayer networking
- [DirectInput FFB](manual/DirectInputFFB.md) - Force feedback steering wheel support (Logitech, Thrustmaster, Fanatec, etc.)

## Other NWH Assets

- **NWH Dynamic Water Physics 2** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/dynamic-water-physics-2-147990) | [Documentation](https://nwhcoding.com/DynamicWaterPhysics/)) - Water interaction and boat physics
- **NWH Aerodynamics** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/nwh-aerodynamics-193240) | [Documentation](https://nwhcoding.com/Aerodynamics/)) - Flight simulation and aerodynamics
- **Wheel Controller 3D** ([Asset Store](https://assetstore.unity.com/packages/tools/physics/wheel-controller-3d-74512) | [Documentation](https://nwhcoding.com/WheelController3D/)) - Advanced wheel physics (included)
- **NWH Common** ([Documentation](https://nwhcoding.com/Common/)) - Shared utilities and components

## Notes

- [European Truck and
  Trailer](https://assetstore.unity.com/packages/3d/vehicles/land/gr3d-european-truck-trailer-010416truk-61269?_ga=2.175134688.311476521.1586122255-1658004452.1582747411)
  and Super
  [Car](https://assetstore.unity.com/packages/3d/vehicles/land/gr3d-super-car-121013sspc-13685?_ga=2.175134688.311476521.1586122255-1658004452.1582747411)
  models provided by GAME READY 3D MODELS .

## Support

If you have any questions, problems or suggestions you can contact us
[here](http://nwhcoding.com/index.php/contact/).
Basic support is included in the price of the asset and we answer within
a few hours.

## Try It Out!

Try it out and see for yourself. Check the out [Demos](manual/Demos.md) page.

<img src="media/try_it_out.png" class="align-center"
data-query="?500" width="500"
alt="Desktop demo. Download demos here." />

## Contents

- Manual
  - [About the manual](manual/index.md)
  - [Setup](manual/Setup.md)
    - [Importing](manual/Importing.md)
    - [Quick Start](manual/QuickStart.md)
    - [Preparing model rotation](manual/FixingModelRotation.md)
    - [Vehicle Setup Wizard](manual/VehicleSetupWizard.md)
  - [Input](manual/VehicleController.md#manual-input)
  - [Vehicle Controller](manual/VehicleController.md)
    - [Vehicle components and state](manual/VehicleController.md#manual-vehicle-components-and-state)
    - [Input](manual/VehicleController.md#manual-input)
    - [Powertrain](manual/VehicleController.md#manual-powertrain)
    - [Sound](manual/VehicleController.md#manual-sound)
    - [Effects](manual/VehicleController.md#manual-effects)
    - [Ground detection](manual/VehicleController.md#manual-ground-detection)
    - [Steering](manual/VehicleController.md#manual-steering)
    - [Brakes](manual/VehicleController.md#manual-brakes)
    - [Damage](manual/VehicleController.md#manual-damage)
    - [Vehicle settings](manual/VehicleController.md#manual-vehicle-settings)
    - [Modules](manual/VehicleController.md#manual-modules)
  - [Wheel Controller](https://nwhcoding.com/WheelController3D/manual/WheelController.html)
  - [NWH Common Scripts](manual/Common.md)
  - [Trailers](manual/Trailer.md)
  - [Dashboard and GUI](manual/GUI.md)
  - [Multiplayer](manual/Multiplayer.md)
    - [Mirror](manual/Multiplayer.md#multiplayer-mirror)
    - [Photon PUN2](manual/Multiplayer.md#multiplayer-pun2)
  - [Steering wheels and force feedback](manual/DirectInputFFB.md)
  - [Render pipelines](manual/RenderPipelines.md)
  - [Add-ons](manual/addons.md)
  - [FAQ](manual/FAQ.md)
  - [Troubleshooting](manual/Troubleshooting.md)
  - [Demos](manual/Demos.md)
  - [Scripting and architecture](manual/Architecture.md)
  - [Upgrading](manual/UpgradeNotes.md)
  - [Changelog](manual/Changelog.md)
  - [Support](manual/Support.md)
- [API Documentation](https://nwhcoding.com/VehiclePhysics/api/)

Online documentation: https://nwhcoding.com/VehiclePhysics/
