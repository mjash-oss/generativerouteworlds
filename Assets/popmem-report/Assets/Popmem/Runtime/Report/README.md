# F04 standalone driving report

Copy `Assets/Popmem/Runtime/Core` and `Assets/Popmem/Runtime/Report`, retaining their `.meta` files. For calculations only, omit `Report/Unity`. No Application, fixture, planner, Resources assets, scene names, URP materials, Playmaker assembly or storage package is required. The module uses the project's existing Unity version and UI Toolkit.

The host supplies measured incidents, a stable run ID, mode, outcome and an explicit scoring policy. The service returns a defensive report snapshot and the deduction for every incident. It never advances a phase, grants earnings, completes a study session, saves a profile or chooses an experimental condition.

```csharp
using Popmem.Domain;
using Popmem.Runtime.Report;
using Popmem.Runtime.Report.Unity;

var report = DrivingReportService.Build(
    "golden-run-001", RunMode.Normal, true,
    new[] { new IncidentRecord {
        incident_id = "golden-run-001-stop-01", category = "stop-violation",
        elapsed_s = 42.5, source = "golden-world-crossing-detector",
        reason = "Crossed without right of way" } },
    new ScorePolicy());
// Fare 5000 cents, tip 9000 cents, total 14000 cents.
var presenter = new PostDriveReportPresenter(
    yourDocument.rootVisualElement, () => yourFsmBridge.ReportAccepted());
presenter.Show(report);
// When leaving the screen:
presenter.Dispose();
```

`yourDocument` and `yourFsmBridge` above are references supplied by the maintained project, not library types. The presenter mounts a single owned child into any `VisualElement`; disposal removes that child and its callbacks while preserving the host UI. Labels wrap and render external incident reasons as literal text. The host supplies the panel/theme and can style the `popmem-driving-report` class or the named labels. Amounts use integer cents internally and invariant `$0.00` display, matching the existing QA currency convention.

## Playmaker integration

1. Add `PostDriveReportComponent` to a GameObject and bind a `UIDocument` in its Inspector (or call `Bind` from the host setup).
2. Populate the public `request` from the measured drive summary in your C# adapter. Use Playmaker's method-call action to invoke parameterless `ShowReport()`. For an isolated dummy demonstration the request can be configured in the Inspector; for a real drive it must contain that run's measured facts.
3. Connect `reportShown`, `continued` and `failed(string)` UnityEvents to your bridge or FSM actions. No vendor API is called or assumed by this module. `ContinueReport()` is a parameterless method for an FSM-owned end-screen button; it emits `continued` at most once per shown report.
4. On `continued`, transition to the assay state. On `failed`, retain the run records and show an error. `LastError` contains a stable code. Disabling the component or calling `HideReport()` releases its presentation.

A small host adapter can hand the typed result to the component before the FSM enters its Report state:

```csharp
reportComponent.request = new DrivingReportRequest {
    run_id = finishedRunId,
    mode = finishedRunMode,
    successful = destinationReached,
    incidents = measuredIncidents.ToArray(),
    policy = approvedPolicy
};
// FSM Report entry action: Call Method -> reportComponent.ShowReport()
// FSM Report exit action: Call Method -> reportComponent.HideReport()
```

These host variables refer to the maintained project's run data. The component also exposes `ShowReport(DrivingReportRequest)` for a direct C# call. No string deserializer silently defaults missing fields. Errors such as duplicate IDs, absent incident lists, nonfinite/negative incident times, unknown categories, invalid modes and unsupported policy versions reject the request. The component relays errors without logging incident text. The maintained project owns how UnityEvents are translated into its installed Playmaker event system; this module has no guessed or pinned vendor APIs.

## Preserved scoring contract

`fare-tip-qa-v1` remains the supplied QA policy: successful Normal and Challenge drives earn a $50 fare plus a bounded $0–$100 tip; FSD earns the fare only; Driving School, Passive and unsuccessful drives earn zero. Stop, speed, collision and user-GPS default deductions remain $10, $15, $25 and $10; mandatory rescue is free. The service deliberately does not interpret button presses as incidents. The host must distinguish a delivered, chargeable GPS instruction from a cancelled request before providing `user-gps`.

`NominalDeductionCents` is the sum of policy deductions before the tip floor or mode restrictions. `AppliedTipDeductionCents` is the actual reduction from the eligible initial tip; it is zero in modes/outcomes without a tip. This distinction prevents a $250 nominal deduction from appearing to remove money from the fare. Large sums use `long` arithmetic. These defaults retain the original candidate's semantics and are not a new approval of scientific thresholds.

Existing callers of `Popmem.Domain.Scoring.Report` remain source-compatible through a wrapper in this module. It delegates to the same calculation, avoiding two competing scoring implementations.

## Checks

`Tests/EditMode/ModularReportTests.cs` exercises measured facts and deduction totals, every existing mode, failed drives, tip floors, wide arithmetic, snapshot isolation and invalid inputs without loading the planner. `Tests/PlayMode/ModularReportPresenterTests.cs` checks UI ownership, literal text, repeated mounting and currency formatting in native UI Toolkit. Unity import/Play Mode execution is a separate acceptance step when the editor is available.
