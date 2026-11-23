# Four prompt memory assay

Copy `Runtime/Core`, `Runtime/Storage` and this folder, including their `.meta` files. The pure `Popmem.Runtime.Assay` assembly does not reference any sample, scene, experiment planner, report or outbox. Its optional nested Unity assembly provides UI Toolkit and FSM-facing components. Use the project's existing Newtonsoft package; no package/version change is required. `Popmem.Domain.Assay` retains the original public namespace for source compatibility.

## C# integration

The host owns a stable run ID, a leased `IStateStore` and an `IClock` (monotonic seconds plus UTC). Entering the assay state opens its own persisted record:

```csharp
using Popmem.Runtime.Assay;

var assay = new AssaySession(store, clock, "golden-run-001");
// Reopening that run resumes its existing record, including completion.
var current = assay.CurrentResponse();
assay.SaveDraft("A route description\nwith preserved Unicode 水");
assay.RetrySubmission(current.response_id, "A route description\nwith preserved Unicode 水", false);
// After four separate submissions:
if (assay.IsComplete) {
    var result = assay.Snapshot(); // defensive copy; includes probe reference and four responses
    // Host decides how to commit its own session/earnings/outbox aggregate.
}
assay.Dispose(); // store still belongs to the host
```

`AssaySession` is independent of `CheckpointState`, `SessionApplication`, `DriveManifest` and `Launch.unity`. The sample application's aggregate completion remains responsible for its own atomic earnings/result/outbox transaction. Adopting this assay does not award earnings or change an experiment phase.

`IAssaySession` exposes `PromptIndex`, `IsComplete`, `CurrentResponse`, `SaveDraft`, `SubmitResponse` and `RetrySubmission`. Existing durable hosts can implement that interface to use the presenter with their own transaction boundary. The sample does so instead of creating a second assay journal.

## Unity and Playmaker integration

Add `AssayComponent` to a host object. Assign an existing `UIDocument` with the Golden World's panel settings if you want the included screen. No theme, UXML, camera, scene lookup or render-pipeline asset is imported from the fixture. Leave `document` unassigned when using an external UI.

An FSM can call `BeginAssay(stableRunId)` after the driving/report state. It creates or resumes local storage beneath `Application.persistentDataPath/PopmemAssay/<run-hash>`. `promptChanged(int)` fires after a durable prompt transition, `completed` after all four submissions are durable, and `failed(string)` provides a diagnostic code. Wire these UnityEvents to the FSM's existing event relay. The project does not include or guess a Playmaker package API.

For a custom UI, bind text changes to `SaveDraft(string)`, submission to `SubmitById(responseId,text,confirmedBlank)`, and expose a separate blank confirmation action. `CurrentPrompt`, `CurrentResponseId`, `DraftText`, `PromptIndex` and `IsComplete` are readable properties. `SubmitResponse(string)` is a current-prompt convenience command; use the stable-ID command when retries or delayed events are possible. `ConfirmBlankResponse()` commits the saved whitespace/empty draft only if it is still blank; it rejects a nonblank draft. `RestoreAssay()` reloads committed state after a storage fault; `CloseAssay()` releases this component's optional local store. Call `CloseAssay()` only after saving any custom UI draft.

For hosts that already own storage, call `Initialize(store,clock,runId)` from a small setup script instead of `BeginAssay`. This avoids multiple leases and makes dependencies explicit. A completed event on resume signals already-durable completion; the host must make its own result/credit handling idempotent.

To embed the UI without a component, construct `AssayPresenter(contentContainer,actionsContainer,session,onError,onChanged)`. It adds/removes only its own children and disposes its callbacks. Check `ActiveField`/`ModalOwnsInput` when gating driving input. The component suspends its own UI when disabled and retains the actual field/draft for re-enable; `CloseAssay` disposes all callbacks. The presenter keeps unsaved text in the actual field on errors and never truncates long input; the model rejects over 20,000 UTF-16 code units.

## Persistence and timing contract

The exact probe is immutable and saved before the first display authorization. Response IDs derive from stable run ID, prompt index and prompt version. Only the current prompt accepts a draft or first submission. Repeating an identical submission by ID returns `false`; conflicting text fails. Whitespace requires explicit confirmation.

Each command copies state, validates, writes, then publishes. Storage failure blocks further commands until a successful `Restore()` rereads disk; this handles failures both before and after replacement without double progression. A restore validates exact wording, response identities, order, bounded text and clock intervals. One host writer must own each state key; a shared store does not provide concurrency control between multiple assay instances.

Restart creates a new segment and accumulates saved elapsed seconds, excluding unobserved downtime. Onset means durable authorization to show a prompt, not calibrated physical display onset. Synchronous persistence can add UI latency. Save drafts as they change and call `SaveCheckpoint` at orderly pause/exit boundaries. UTC correspondence is stored alongside monotonic intervals; UTC is not used to calculate response latency. The assay captures text only and does not interpret memory performance.

Focused independent checks are in `Tests/EditMode/ModularAssayTests.cs`. Unity UI/import testing remains a separate native-editor check; managed tests do not emulate UI Toolkit.
