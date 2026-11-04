# Input Manager Scene Input Provider

Scene-level input provider using Unity's legacy Input Manager system. Handles camera controls, character movement and scene navigation.

It belongs to **NWH Common**. Camera, GUI, and vehicle-switching controls are separate from vehicle controls such as steering, throttle, and brakes.

## Purpose

`InputManagerSceneInputProvider` handles:
- Camera rotation and panning (with optional mouse button modifiers)
- Camera zoom
- Camera/vehicle switching
- Character movement (FPS controls)
- GUI toggling

For vehicle-specific input (throttle, steering, brakes), use `InputManagerVehicleInputProvider` instead (see [Input](VehicleController.md#manual-input)).

## Setup

1. Add `InputManagerSceneInputProvider` component to a GameObject in your scene
2. Configure required axes in Project Settings > Input Manager:
   - `CameraRotationX` - Horizontal camera rotation (e.g., Mouse X)
   - `CameraRotationY` - Vertical camera rotation (e.g., Mouse Y)
   - `CameraPanningX` - Horizontal camera panning
   - `CameraPanningY` - Vertical camera panning
   - `CameraZoom` - Camera zoom (e.g., Mouse ScrollWheel)
   - `FPSMovementX` - Character horizontal movement
   - `FPSMovementY` - Character forward/back movement
3. Configure button mappings for:
   - `ChangeCamera` - Switch camera (default fallback: C key)
   - `ChangeVehicle` - Switch vehicle (default fallback: V key)
   - `ToggleGUI` - Toggle UI visibility (default fallback: Tab key)
   - `CameraRotationModifier` - Mouse button for rotation (default: Mouse0/left-click)
   - `CameraPanningModifier` - Mouse button for panning (default: Mouse1/right-click)

## Properties

- **requireCameraRotationModifier** - If true, camera rotation requires holding the rotation modifier button (e.g., left mouse button)
- **requireCameraPanningModifier** - If true, camera panning requires holding the panning modifier button (e.g., right mouse button)

## Complete Documentation

Architecture, custom providers, and advanced usage are covered in:

**[NWH Common - Input System](https://nwhcoding.com/Common/manual/Input.html)**

## Related

- [Input](VehicleController.md#manual-input) - Vehicle-specific input configuration
- [Vehicle Input Handler](VehicleController.md#manual-input) - Vehicle input processing
