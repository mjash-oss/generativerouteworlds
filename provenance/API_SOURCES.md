# Native API reference provenance

Reference documentation was inspected during this bounded run (2026-09-30).
No Unity installation or package resolver was available. The URLs below record
what was consulted; an API documentation match is not a compile/import test.
The input guide itself does not pin package versions. A proposed compatible
Unity-6000.0 target is explicit in `ProjectVersion.txt` and the candidate manifests.

| Reference | Role in this candidate |
|---|---|
| https://unity.com/releases/editor/whats-new/6000.0.62f1 | Proposed editor release/changeset, not installed editor |
| https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html | Native `-runTests`, `-testPlatform`, `-testResults`, `-testFilter` commands |
| https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/api/UnityEngine.InputSystem.InputSystem.html | Project-wide actions and edit-mode-only `InputSystem.actions` assignment |
| https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/UISupport.html | Native UI Toolkit/input integration, not bespoke UI routing |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.NavigationSubmitEvent.html | Native button submission test event |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/CharacterController.Move.html | Native movement/contact facility |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SceneManagement.SceneManager.LoadSceneAsync.html | Native additive scene lifecycle |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.UIDocument.html | Native document presentation |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/UIElements.PanelSettings.html | Runtime native panel/theme ownership |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MaterialPropertyBlock.html | Bounded appearance without per-instance material cloning |
| https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-persistentDataPath.html | Platform-owned persistence root |
| https://docs.unity3d.com/Packages/com.unity.nuget.newtonsoft-json@3.2/manual/index.html | Unity-supported serializer package, JSON.NET 13.0.2 |

Pins: Unity 6000.0.62f1 (`f99f05b3e950`), Input System 1.14.2, Test Framework 1.4.6,
Unity Newtonsoft package 3.2.2. The hand-authored lock is marked unresolved in
acceptance. A licensed editor must resolve/verify transitive dependencies on a
review copy. No speculative paid-package assembly references were added. Profiler
markers use native Unity; no speculative performance-package dependency is added.
Supplementary `dotnet test` targets net8.0/NUnit, but its restore/compile also did
not run and is not a substitute for Unity tests.
