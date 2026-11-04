# Input System Scene Input Provider

Unity Input System implementation for scene and camera controls.

## Overview

`InputSystemSceneInputProvider` extends `SceneInputProviderBase` and maps camera and scene-navigation controls through `SceneInputActions` in Unity's new Input System.

## Properties

- **requireCameraRotationModifier**: If true, requires holding a modifier button to rotate the camera
- **requireCameraPanningModifier**: If true, requires holding a modifier button to pan the camera

## Functionality

Provides input for:
- **Camera Rotation**: Mouse/stick input for rotating the camera
- **Camera Panning**: Mouse/stick input for panning the camera
- **Camera Zoom**: Scroll wheel or zoom axis
- **Change Camera**: Switch between available cameras
- **Change Vehicle**: Switch between vehicles in the scene
- **Character Movement**: First-person/character controls
- **Toggle GUI**: Show/hide the user interface

## Configuration

Input mappings originate in the Common package's `SceneInputActions` asset, whose shipped wrapper
is frozen for deterministic package imports. Use runtime rebinding or a project-owned action
asset/provider for project-specific controls. Maintainers of a writable embedded package should
follow the explicit regeneration workflow in the
[NWH Common Input documentation](https://nwhcoding.com/Common/manual/Input.html).

Default controls typically use:
- Right mouse button + mouse movement for camera rotation
- Middle mouse button + mouse movement for camera panning
- Mouse scroll wheel for zoom

## See Also

- [Input Setup](Setup.md) - General input system configuration
- `SceneInputProviderBase` (NWH.Common.Input) - Base class
