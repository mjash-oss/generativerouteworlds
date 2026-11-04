# Wheel Controller 3D

If you are looking for a complete vehicle physics package with WC3D
included, check out [NWH Vehicle
Physics](https://assetstore.unity.com/packages/tools/physics/nwh-vehicle-physics-107332).

For setup instructions click [here](WheelController.md) or see the [Setup Guide](WheelController.md).

Wheel Controller 3D is a complete alternative to the Unity’s inbuilt
wheel collider. It allows for more realistic vehicle behavior, complete
customization and 3D ground detection. No more “stick” wheels!

![WheelController3D Demo](../media/inspectors/WheelController.Wheel.png)

Features:

- Wheel has width and length, not only a single point in the middle.
- API with almost no differences from Unity's inbuilt WheelCollider - familiar and easily swappable.
- Fully customizable via custom inspector. Adjust spring, damper, friction curves, geometry, etc.
- Adjustable camber, caster and rim offset.
- Pacejka friction model with support for different surfaces.
- Friction preset system that uses ScriptableObjects for easy surface switching.
- **High-frequency substepping** - runs wheel physics at up to 200Hz for improved stability.
- **Anti-roll bar (ARB) system** - per-axle roll stiffness for handling tuning.
- **Static friction system** - prevents low-speed jitter and enables stable parking on slopes.
- **Per-wheel ABS/TCS** - integrated stability control for anti-lock braking and traction control.
- **Force feedback support** - aligning moment and tire scrub data for steering wheel integration.
- Adjustable at runtime.
- Adjustable ground detection resolution with multi-threading for very low performance impact.
- Can handle wheel visuals by itself (rotation and position).
- Suitable for different kinds of vehicles: cars, trucks, motorcycles, tanks, etc.
- 0.03 ms of CPU time per frame for an average wheel.
- Easy to set up.
- C# source code included.  

Try it out:
- [Windows](https://drive.google.com/open?id=1rdVCw-NqsDyL4w5asUU_leUsO4PRPEY3)
- [MacOS](https://drive.google.com/open?id=1c3HGJCAkgu5aHqx_L8-RBnqQbiFbMJhK)
- [WebGL](http://46.101.247.190:9999/)

More info:
- [YouTube](https://www.youtube.com/channel/UCwCAOrg65OZT6GJ340i_Ksw)
- [Forums](https://forum.unity.com/threads/wheel-controller-3d-customizable-three-dimensional-alternative-to-wheelcollider.441618/)
- [Setup Guide](WheelController.md)

Buy WheelController3D: [Unity Asset
Store](https://assetstore.unity.com/packages/tools/physics/wheel-controller-3d-74512)
