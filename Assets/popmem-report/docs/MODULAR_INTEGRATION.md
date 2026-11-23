# Selective Golden World integration

This revision makes F04, F10 and F11 separately adoptable. The Golden World and its Playmaker FSM remain responsible for driving and high-level transitions. The runtime modules own their calculations, response state or queue state. None imports the fixture planner, `SessionApplication`, `BootstrapRoot`, input actions or `Launch.unity`.

## Copy only the needed feature

Paths use the existing Unity `Assets/Popmem` casing. Keep every accompanying `.meta` file.

| Feature | Copy under Assets/Popmem/Runtime | Optional UI assembly | Public entry point |
|---|---|---|---|
| F04 report | Core, Report | Report/Unity | DrivingReportService.Build; PostDriveReportComponent |
| F11 four-prompt assay | Core, Storage, Assay | Assay/Unity | AssaySession; AssayComponent |
| F10 local outbox | Core, Storage, Outbox | Outbox/Unity | LocalOutbox; LocalOutboxComponent |

`Core` holds shared records, guards, identity hashing and ports. `Storage` holds canonical JSON and the leased filesystem store. Storage and outbox use the already pinned Newtonsoft package. Pure assemblies have `noEngineReferences`; Unity wrappers are separate nested assemblies. You may omit a feature's `Unity` directory for a custom presenter. Retained namespaces such as `Popmem.Domain` and `Popmem.Application` preserve source and stored record-type compatibility; they do **not** imply a dependency on the old assemblies of those names.

Do not import `Samples/Fixture`, project settings, package manifests, `Tests`, `Editor`, historical evidence or synthetic examples when adopting a runtime feature. If adopting more than one feature, share the same Core/Storage files and GUIDs. Do not install parallel copies under different paths.

Module tests are separately importable under `Tests/Modules/<Feature>`, with their own test-only assemblies and no fixture references. Add `--include-tests` to the export command to include them.

Generate a feature-only ZIP with `python3 scripts/export_module.py assay --out /absolute/path/assay.zip` (or `report` / `outbox`). Exports include module metadata and the integration guide, but do not change the recipient project's packages or settings.

## Playmaker flow

Use this flow in the maintained project:

`Intro → Driving → End screen → Report → Assay → Queue result → Complete`

1. Driving accumulates measured `IncidentRecord` facts. A small Golden World adapter supplies `DrivingReportRequest` with a stable run ID, mode, outcome, incident list and the chosen supported `ScorePolicy`. Incident time is elapsed seconds; amounts are integer cents.
2. Add `PostDriveReportComponent` to the end-screen object and assign its `UIDocument`. Populate `request` from the adapter; invoke parameterless `ShowReport` using the installed Playmaker Call Method action. The `reportShown`, `continued` and `failed(string)` UnityEvents are the outgoing signals. The Continue button or `ContinueReport` can trigger the FSM's next state. Displaying a report does not grant earnings.
3. Add `AssayComponent`, bind a `UIDocument` and panel/theme from the Golden World, and call `BeginAssay(stableRunId)`. Its standalone convenience store is under `Application.persistentDataPath/PopmemAssay/<hashed run ID>`. Reusing that stable ID resumes the saved assay; a distinct ID starts a distinct assay. IDs must be globally unique in the host's study/profile scheme. Alternatively, a setup adapter calls `Initialize(store, clock, runId)` to share host-owned storage.
4. The assay emits `promptChanged(int)`, `completed`, and `failed(string)`. Its presenter supplies multiline text, draft saving and explicit blank confirmation. For an external UI, bind `SaveDraft`, `SubmitResponse`, or stable-ID `SubmitById`. `ConfirmBlankResponse` only confirms an already blank draft. `completed` means all four separate submissions are durable, not that an earning or upload has occurred.
5. Initialize `LocalOutboxComponent` once with the host-owned `IStateStore`, `IClock` and `IDataTransport`. Set `payloadId` and `payloadJson`, then call `Enqueue`. Its `queued(string)` event means the queue record is durable. Call `FlushOne` explicitly when desired. `acknowledged(string)`, `failed(string)` and `idle` distinguish outcomes. No networking or background retry starts implicitly.
6. On a failure, leave the FSM in an error/retry state. After resolving a storage error call `RestoreAssay` or outbox `Restore` to reload committed state before retrying. Reuse the same response or payload IDs. Do not create fresh IDs to hide an uncertain save/send.

UnityEvents do not themselves depend on Playmaker. Use the actual installed Playmaker event bridge or a tiny local listener to send your named FSM events; this repository intentionally does not guess a vendor API or install Playmaker. These public methods and events are provided, but binding to your installed Playmaker version still needs native integration testing.

## Minimal C# handoff

The following is the work your own driving/FSM adapter performs; it needs no fixture object:

```csharp
// measuredIncidents comes from the Golden World's detectors, not its planner.
reportComponent.ShowReport(new DrivingReportRequest {
    run_id = stableRunId,
    mode = RunMode.Normal,
    successful = true,
    incidents = measuredIncidents,
    policy = new ScorePolicy()
});
// On reportComponent.continued:
assayComponent.Initialize(hostStore, hostClock, stableRunId);
// On assayComponent.completed, capture a serializable result owned by your host:
var responses = assayComponent.Snapshot();
localOutbox.Enqueue("result-" + stableRunId, responses);
// Optional later explicit transfer:
localOutbox.FlushOne(boundTransport);
```

Use `Popmem.Domain`, `Popmem.Runtime.Report`, `Popmem.Runtime.Assay`, and `Popmem.Runtime.Outbox` as appropriate. UI component namespaces append `.Unity`. Each module README contains a complete invocation example and failure contract.

## Transaction ownership

Independent modules intentionally do not award study credit or mutate the Golden World's phase ledger. `AssaySession` owns its dedicated response journal. `LocalOutbox` owns a separate queue journal. There is no cross-journal atomic transaction between them. A host should persist its pending finalization intent and retry the stable payload ID after restart; identical repeated enqueue is idempotent, changed content is rejected. If earnings, completion and queue intent must commit together, retain a host-owned journal and use `OutboxDispatcher` with the host's transaction callback. The optional Astra fixture demonstrates that approach and preserves its atomic profile completion transaction.

One `FileStateStore` leases one dedicated directory and runs on its owner thread. Share that object between modules rather than opening multiple leases. Give independent assay/outbox state keys distinct names. Modules do not dispose injected stores. The owning setup script disposes modules first, then the store. Filesystem failures preserve originals and do not trigger silent rollback or migration.

## What remains policy

The inherited `fare-tip-qa-v1` rules retain a $50 fare, up to $100 tip and configured incident deductions. Mandatory rescue is free; FSD has fare only; Passive and Driving School have no reward. A `user-gps` incident must represent a chargeable delivered instruction when integrating with the scope guide. The fixture's old diagnostic GPS request remains a labeled QA simplification. This refactor adds no detector, study unlock rule, server, microphone or automatic response interpretation.

The standalone assay preserves the exact four `assay-1-v1` prompts. Timestamps represent durable authorization to display and observed text events; they are not calibrated visual onset. Monotonic elapsed time excludes unobserved downtime on restart. Text is not silently truncated; overlength input is rejected and retained in the native field.

## Native adoption checks

Use Unity **6000.0.62f1**, the supplied pins and the recipient's approved URP configuration. The supplied bundle actually has no URP dependency or render-pipeline asset; no version has been invented or added. The modules use UI Toolkit and pure C#, and their UI contains no fixture shader dependency. The optional legacy fixture still uses `Unlit/Color` and needs separate URP commissioning.

Compile in Unity, execute the new Play Mode tests, bind your installed FSM actions, check keyboard focus/blank confirmation/disable and re-entry, and test save/restart/uncertain send on the target filesystem. Managed passes establish C# behavior and dependency isolation, not native Unity/UI/Playmaker acceptance. Keep the source version and your adoption evidence in a small review commit, as scope-guide sections 2, 4 and 17 describe.
