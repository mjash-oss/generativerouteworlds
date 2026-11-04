# Render Pipelines

Wheel Controller 3D declares Universal Render Pipeline (URP) `17.0.3` as a package dependency, and
the shipped Base Sample visuals are authored for URP. The wheel-physics runtime does not select a
render pipeline through scripting symbols.

> **Vehicle Physics projects:** When Wheel Controller is installed as part of NWH Vehicle Physics
> 2, follow that product's render-pipeline and sample-conversion guidance for the complete vehicle
> project.

## Universal Render Pipeline

URP is the supported configuration for the shipped sample:

1. Use the URP version resolved for the project's Unity version.
2. Assign the project's URP Render Pipeline Asset in **Project Settings > Graphics** and in any
   Quality-level overrides used by the target Unity 6 Build Profile.
3. Import the Wheel Controller Base Sample after importing the NWH Common Base Sample.

No NWH scripting define is required.

## High Definition Render Pipeline

There is no `NWH_HDRP` symbol or HDRP-specific compile path in the current Wheel Controller
package. Adding that symbol has no effect.

To use the wheel-physics runtime in an HDRP project:

1. Back up or branch the project before changing render pipelines.
2. Install and configure the HDRP version that matches the Unity Editor.
3. Create HDRP-compatible copies of the sample materials and shaders used by your project.
   URP-authored or custom materials may require manual shader and property reassignment.
4. Replace particle and other effect materials with HDRP-compatible equivalents, then verify every
   imported scene in the target Build Profile.

Use Unity's current
[material upgrade guidance](https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-material.html)
for the conversion paths supported by that Editor version. Do not rely on the removed HDRP Wizard
steps or on an NWH scripting define.

## Built-in Render Pipeline

The current package still declares URP, and its Base Sample is not a Built-in Render Pipeline
sample. Unity 6 does not provide the old documented **URP to Built-in** conversion workflow.

The wheel-physics runtime itself has no render-pipeline define. If a project must render with the
Built-in pipeline, use project-owned scenes and Built-in-compatible material/shader copies instead
of treating the URP sample visuals as ready to use. Keep the declared package dependencies intact;
do not delete package assembly definitions or edit the package manifest as a conversion
workaround.
