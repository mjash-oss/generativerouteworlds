DirectInput Force Feedback Sample
=================================

This self-contained sample provides steering wheel input and force feedback using the DirectInput API.
It includes the DIInputManager required by its prefabs and supports DirectInput-compatible devices
from Logitech, Thrustmaster, Fanatec, Moza, Simagic, Simucube, and other manufacturers.

REQUIREMENTS:
- Unity-DirectInput 1.2.1 libraries, installed in Package Manager using Add package from git URL:
  https://github.com/arescec/Unity-DirectInput-NVP2.git#v1.2.1
  Use the full URL, including #v1.2.1, to install this library release.
  Installing it needs a Git client (2.14 or newer) on your PATH.
- NWH Vehicle Physics 2 installed (its package dependencies are installed automatically)
- Unity 6000.0.80f1 or newer
- Windows with a Windows 64-bit profile active in File > Build Profiles
- Active Input Handling set to Input System Package (New) or Both
- DirectInput-compatible steering wheel with force feedback

Importing this sample into a project without Unity-DirectInput will not break compilation.
The sample assembly is skipped until the package is present, so import order does not matter.
If an older Unity-DirectInput is installed, one compiler error names the version and the URL.

Do not import the obsolete DirectInput package sample named "NWH Vehicle Physics 2 v13 FFB
Sample Demo". This v14 sample already supplies the current manager and integration.

DEMO SCENE SETUP:
1. Install Unity-DirectInput with the full Git URL above and restart Unity
2. Import Direct Input FFB Sample from NWH Vehicle Physics 2 > Samples in Package Manager
3. Open Scenes/NVP2 FFB Demo.unity in the imported sample folder
4. Configure your bindings and wheelbase settings below, then enter Play mode

Unity-DirectInput supplies only the DirectInput and force feedback libraries. This NVP2 sample
includes the scene, vehicle, driving area, camera, and FFB components. No other samples are needed.
The two imports can be done in either order; no scripting defines or assembly reference edits are required.

The demo scene already contains the DirectInputManager and FFBInputProvider objects. Set
wheelbaseTorque on FFBInputProvider to your wheel's peak torque in Nm before driving, and set
its Device Rotation Range to match your driver software.

MANUAL SETUP (for your own scenes):
1. Add one DirectInputManager prefab to the scene
2. Add the FFBInputProvider prefab and assign its target VehicleController
3. Optionally add FFBVehicleSettings to a VehicleController for per-vehicle tuning

Only one DIInputManager should exist in a scene. Use its FFB Device Search Term to prefer a device;
leave the term empty to use the first available FFB-capable device.
If that device is unplugged, the manager clears its selection and stops output. A reconnected
device, or a new matching device with a different serial, is selected and acquired automatically.

PER-VEHICLE TUNING:
Add the FFBVehicleSettings component to your VehicleController GameObject.
The coefficients multiply the base force values calculated by the input provider:
- overallCoeff: Master multiplier for all forces
- satCoefficient: Self-aligning torque multiplier
- mechanicalTrailCoeff: Load-derived steering weight multiplier
- centeringCoeff: Centering force strength
- frictionCoeff: Damper/friction at speed
- lowSpeedFrictionCoeff: Friction when stationary

AXIS MAPPING:
Steering uses the physical DirectInput axis named by FFBInputProvider.steeringAxis (X by default).
Pedals, handbrake, and shifter controls use logical DIInputManager mapping names. For each mapping,
set Input Name to the physical control reported by your device. Inputs are normalized to 0..1;
use the mapping/provider inversion controls and deadzones for calibration.

BUTTON MAPPING:
Configure each logical shift mapping to the physical button reported by your device. Add mappings for
optional controls whose logical names are not already present.

FORCE FEEDBACK EFFECTS:
- Constant Force: high-rate rack/self-aligning torque, road detail, impacts, and soft lock
- Damper: Speed-dependent friction
- Spring/Friction: optional centering and dry-friction effects

For more information, visit:
https://nwhcoding.com/VehiclePhysics/manual/DirectInputFFB.html
