# Changelog

## 14.3.1 (2026-09-21)

- URP pipeline assets renamed: `NWH_URP_Ultra_PipelineAsset` is now `NWH_URP_Desktop_PipelineAsset` and `NWH_URP_Low_PipelineAsset` is now `NWH_URP_Mobile_PipelineAsset`, both with lighter default settings. Asset GUIDs are unchanged, so existing Quality Settings references keep working.
- Documentation: PDFs moved from the hidden `Documentation~` folder to `Documentation`, visible in the Project window.
- Samples: the welcome message window scrolls.

## 14.3.0 (2026-09-09)

- Released Common 14.3.0, required by Aerodynamics 14.3.0 and DWP UPM 14.3.0.
- NUI row sizes now follow Unity's inspector metrics. `fieldHeight` and `fieldSpacing` are properties instead of constants; update constant-only uses and recompile custom editors. See [Upgrade Notes](UpgradeNotes.md).
- Fixed composite center-of-mass and inertia calculations; retained obsolete beta entry points.
- Fixed mass-affector refresh and warnings. Direct writes to mass, center of mass and inertia apply without `MarkDirty()` again.
- Shifting Origin now includes persistent and runtime-spawned objects, restores interpolation and exposes an `OnShift` event.
- Added `Vehicle.ResetVelocityCache()`, `CanUseAutomaticInput` and input-availability callbacks.
- Fixed vehicle acceleration calculations and preserved Rigidbody extrapolation.
- Restored v13 Vehicle property aliases and `InputProvider.InstanceCount`. Acceleration values use the corrected reference frame.
- Fixed FPS camera pitch, walk direction and mouse-wheel zoom.
- Exposed VehicleChanger events and handled undefined enter/exit tags.
- Fixed editor cache misses and saved NUI tab selection.
- Added separate manual/API inspector links and reduced inspector lookup allocations.
- Added batch undo for URP conversion and fixed Dedicated Server scripting defines.
- Fixed resolution-dependent demo dragging and fractional FPS display.
- Input Actions wrappers no longer regenerate during import.
- Removed the unused Burst dependency; URP remains required.
- Added Package Manager documentation links and corrected store links, Discord invitations and package metadata.
