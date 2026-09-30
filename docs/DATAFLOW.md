# One traced end-to-end dataflow

This is a **source-level trace with independently authored numeric examples**, not a
record of a player that ran. The executed artifact tests inspect the examples;
Unity must still execute the actual journey. Paths below are relative to the repo.

## 1. Resolve and preserve identity, selection and intent

`UnityAdapters/BootstrapRoot.cs` is the composition root. `LaunchResolver` selects
built-in local defaults or a strict full JSON document, then explicit `--qa-*`
arguments. A full JSON document is not a partial patch. The launcher records
resolved day/session/content-slot/direction/mode, provenance of explicit overrides,
test-driver flag and operator/QA-rerun reasons. Omitted resume fields never rewrite
the immutable plan. An explicit conflicting resume field is rejected.

Example input: dummy `QA-001`, `day-001` ordinal 1, `session-001`, `slot-001`, A→B,
Normal. `DummyIdentity.Resolve` derives the following fictitious participant root:

`cfd3bc90f47689cfae3b475c3bf75225e095225199261135546a95fc5682a67e`

The alias is a separately rerollable display value. The root, not the nine-digit
display code, identifies the profile directory. No institution identifier, HMAC
secret, authentication, or cross-device identity service is present.

## 2. Plan once, before realization

`SessionApplication.NewRun` → `FixtureWorld.Create` → `Planner.Day` →
`Planner.Content` → `Planner.Overlay` → validation → `ImmutableRecords.Put`.

The independent pre-code ledger records:

| Key | Exact value |
|---|---|
| day root | `449deaf0e2d2fa733b3127ff9ecde58fc43354d349b10c173d4825a1d1065ad4` |
| base drive | `7ec7a04b6006334955846632a1fc4e2e65fb2b71d3c0534d61e98c4b0b8c010a` |
| object-00 class key | `7683131dc6b9f1bf120e26a464bb2ffc6df29f056a1700c2e00a29f347b95b85` |
| class / identity | `industrial` / `persistent-industrial` |
| appearance U / V | `0.46678250066146243` / `0.8100277547234225` |
| behaviour draw | `0.9388398182890156` |

These values come from `golden/seed-ledger-qa-001.json`, computed before C# was
written. At canonical s=15 m, the first encounter uses prior [.70,.20,.10].
Class selection precedes persistent-identity appearance. Behaviour, event and
signal streams are independent named derivations. Alias and execution-order
changes do not move them. The C# comparisons to these constants are **NOT_RUN**.

World, day and drive envelopes are written and verified before the profile journal
references them. Run/segment IDs and wall time are outside the scientific content
hash. `examples/synthetic-v1/drive.json` illustrates a full planned
record; its content ID is a candidate example, not proof of native reproduction.

## 3. Enter the native scene and move through the fixed fixture

`NativeSceneProvider` calls `SceneManager.LoadSceneAsync` and publishes its one
explicit `FixedFixture` root. The fixture creates fixed primitive road/branch/zone
geometry, not terrain or a procedural environment. `SceneReady` permits Ready;
Begin permits Driving. `KeyboardDriverInput` uses native Input Actions. The
alternative **dummy scripted test driver** feeds the same `IDriverInput` boundary.
Both request controls from the **dummy CharacterController kinematic mover**.
Requested controls, applied assists and measured movement are distinct records.

`SessionApplication.Tick` projects measured pose through `FixtureRoute.Query`.
Canonical s and u always mean A→B world coordinates. Travel progress is separate
and reverses appropriately. Zone weights come from the fixed passages. Off-route
recovery holds approved planned progress and suppresses new scientific calls;
actual pose, elapsed time, signal time and potential visibility continue.

## 4. Realize a planned object without redrawing

At eligibility, `BeginCall("object-00")` commits Started before a scene effect.
`FixedFixture.InstantiateCall` passes the saved class and U/V to
`PrimitiveObjectView`; its visual child changes within the class envelope while
its safety collider stays fixed. `BindObject` records a segment-specific
`ObjectInstanceManifest`. A failure is recorded, not replaced with a new sample.

The signal renderer and dummy actor consult the same authoritative right-of-way
model. Crossing while Player is not permitted appends the reference incident.
At s≈90 m, the eligible event is handed through `IEventExecutor` to the single
native roadside pulse variant. Started, failed/interrupted, and completed outcomes
remain distinct. No unsupported event is silently mapped to the pulse.

`FixedFixture.Observe` records instantiated/frustum/distance/duration evidence.
The criterion is a QA potential-exposure rule, **not occlusion, attention or
memory**. The original DriveManifest never becomes an observation ledger.

## 5. Report, then save and display the exact assay

At the destination, `FinishDrive` ends unresolved calls explicitly and creates a
versioned report. `BeginAssay` saves the immutable ProbeManifest **before** the
journal commits first-prompt onset. `FixturePresenter` uses UI Toolkit documents,
multiline TextFields, buttons and native focus. Text focus/modal ownership disables
driving input actions. Four responses are separate and ordered:

1. Summarize the route.
2. Describe the different zones you remember along the route.
3. Describe key moments you remember from your drives.
4. Describe turn-by-turn directions to help a relief driver fill in for you.

Each change passes `IResponseCapture.SaveDraft`; durable draft, onset/first-input/
submission UTC and elapsed clocks, segment identities, final text and version are
recorded. A blank requires confirmation. A duplicate response-ID retry cannot
submit the next prompt. A write failure retains visible unsaved text and blocks
progress until committed disk state is recovered. Response text is never a path,
code expression, score, model prompt or generic telemetry message.

## 6. One durable completion, not three independent writes

`Complete` validates all four submissions and outbox capacity. Its transaction
applies idempotent completed-run/study-session identity and earnings, creates an
immutable result payload, then commits **participant + checkpoint + responses +
outbox item** in one profile-journal write. The profile is the commit authority.
The no-incident Normal QA example has 5,000 + 10,000 = 15,000 cents, not a promise
that a native run has no incident. An authorized rerun does not earn or count twice.

`FileStateStore` writes a temporary envelope, flushes and closes it, reads and
checks it, then replaces/rotates the committed version. A pre-commit failure leaves
the old profile authoritative. A post-replace exception is commit-uncertain:
commands are blocked and Restore reads the disk rather than retrying stale memory.

## 7. Restore and retry the same payload

Restore resolves/checks every immutable dependency, starts a new execution segment,
records interruption, resets the monotonic origin and excludes downtime. It does
not reset seeds or promise bit-identical physics. In-flight events become
Interrupted. Rehydrated objects have new realization IDs and new exposure entries;
retained prior exposure is not silently replaced.

`FlushOne` first persists an attempt, then calls `IDataTransport`. The durable
**dummy** sink can accept and then time out. Restart/retry uses the same payload ID
and hash, receives a simulated duplicate acknowledgement, and validates both
before marking acknowledged. Receipt identity and `simulated=true` are checked.
No server receipt or exactly-once production guarantee is claimed.

## Verification anchors

Inspect `TestSupport.Traverse` for the explicitly synthetic domain integration
path; `NativeFixtureTests.ScriptedNativeFixtureEndToEnd` for a native-test path;
`BootstrapRoot` smoke stages for the actual field/restore/outbox player path;
and `oracles/record_checks.py` for independent byte/hash inspection afterward.
All C#/native paths are authored **NOT_RUN**. Only the independent Python
artifact/oracle evidence in `verification/ACCEPTANCE.md` was executed here.
