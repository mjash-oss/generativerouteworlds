# Architecture and ownership

## Authority, not a framework

The supplied v4 guide is the behavioural authority. The two sketches supplement the menu/load/route/event/store flow. Their whiteboard/notebook images were inspected, but illegible details were not reconstructed as facts. The workbook, full F00–F11 ownership definitions and original student tests are absent (C01). No named student ownership is reassigned or invented. Component boundaries below are proposed candidate boundaries for review, not a claim to supersede established external ownership.

| Assembly | Owns | Must not own |
|---|---|---|
| `Popmem.Domain` | Serializable scientific records; identity derivation; categorical plans; route/context mathematics; signal, call, exposure, history, score and completion reducers | MonoBehaviour, assets, filesystem, wall-clock acquisition, UI or vendors |
| `Popmem.Application` | One active profile/run; launch precedence; immutable-record references; copy/persist/publish transactions; checkpoint segments; response capture; durable outbox | Physics, scene loading, renderer, real identity/network service |
| `Popmem.UnityAdapters` | One composition root; native scene loading; UI Toolkit; Input System; CharacterController; primitive factories; signal renderer; pulse executor; Unity clock | Scientific randomization from a frame loop, hidden singleton state, paid assets |
| `Popmem.Editor` | Pin/stamp validation, native project setup and BuildPipeline entry points | Player/runtime ownership |
| Test assemblies | Public-contract oracles, controlled clocks/stores, native scene/contact/UI tests | Production profile paths or research records |

`BootstrapRoot` is the visible composition root. It constructs a fictitious identity, one leased `FileStateStore`, clock, `SessionApplication`, local dummy sink and `FixturePresenter`. A `NativeSceneProvider` loads one additive fixture scene. The provider resolves exactly one explicitly named fixture root within the scene it just loaded, not a global scene/service search. The root passes plans to the fixture and routes measured controls/pose back to the application.

The reference does not reproduce Unity rendering, physics, input routing, UI events, scene scheduling or tests. Unity's native components own those operations. Domain functions are pure apart from reducers that explicitly mutate an uncommitted working copy. Application snapshots are defensive serialized copies; callers cannot mutate the authoritative journal through getters.

## Planned versus executed

`WorldManifest` replaces MapManifest; `CheckpointState` is the saved snapshot, not a second SessionState authority. World, Day, Drive, Probe and result payloads are immutable, content-addressed records. `DriveManifest.content` is the scientific plan; run ID and mode overlay are outside its content hash. Run/segment IDs are execution identifiers, not seed inputs. Event/object instances copy the frozen call and record realization IDs. They never substitute a fresh draw after failure.

The guide's class → identity/appearance → behaviour separation is implemented with independent SHA256-framed streams. A class-specific recurring identity at the first candidate slot preserves its two appearance coordinates whenever that identity recurs on later days. Other instances are anonymous to that drive/call. A recurring identity is not guaranteed to appear on every day. A mode overlay changes only its authorized policy/input capability labels; most gameplay modes are unavailable in the native UI. Execution order never consumes a global random stream.

`FixtureRoute` is deliberately an analytic adapter for the authored graph, not a general pathfinder. Application construction currently binds that concrete fixture route and `FixtureWorld.Create`; general route/world injection is a known replacement point, not falsely advertised as a drop-in production world adapter. Context priors and encounter count are separate. Only neutral day intensity factors are executable in the six-candidate fixture; nonneutral factors fail with `unsupported-intensity-model` instead of being silently ignored.

## Transaction and failure model

One `ProfileJournal` contains participant ledgers, day/session history, checkpoint, response drafts/submissions, launch records and outbox. A command copies the last committed journal, incorporates current measured checkpoint state, applies its change, writes and verifies the new journal, then publishes it in memory. Completion writes its immutable result payload first, then commits the completion marker, four submitted responses, ledger/session tally and queue item together in the journal. Orphan immutable files may remain after a failed enclosing transaction; they are not accepted results.

`FileStateStore` uses an exclusive lease and a single owner thread. It writes a uniquely named temporary file, flushes it to disk, closes it, reads/decodes/checks its contents, then uses `File.Replace` with `.previous` or initial `File.Move`. It preserves interrupted temporaries. A checksum-invalid primary is rejected even when `.previous` is readable; no silent scientific rollback or migration is performed. Operators must review recovery outside the candidate. Filesystems and directory durability remain native-platform acceptance work; no universal atomicity or power-loss guarantee is asserted.

Before-replace errors leave the prior journal committed. After-replace errors are commit-uncertain: the app blocks commands and must reread/validate disk through Restore. It must not retry a stale working copy that could award twice. Manifest-write failures cannot advance phase. Native errors disable movement and display a safe-stop diagnostic; an unsaved UI draft remains in its actual field until process exit. Exception logs exclude response text.

Outbox intent and attempt history are durable before a send. A timeout after local dummy acceptance remains pending; retry uses the same key/hash. The sink writes an idempotent local acceptance record before returning a simulated receipt. Hash/identity/status/simulated flag and deterministic receipt ID must all match before acknowledgement. Pending capacity is64, attempt history1024; exhaustion is explicit, never eviction. Production exactly-once semantics require a cooperating server and are not demonstrated here.

## Lifecycle and clocks

Launch → SceneLoading → Ready → Driving → Report → Assay → Complete. Driving may pause or enter Recovery; errors/abort are explicit. Arbitrary phase jumps are unsupported. Resuming records a new segment and interruption, resets the monotonic origin, keeps accumulated run elapsed time and excludes unobserved downtime. Completed calls stay completed; in-flight calls become Interrupted, not replayed. Recreated completed objects get new segment-specific instance IDs and a new exposure record; old eligible exposure evidence is retained.

Canonical A→B distance `s_m` and `u=s_m/120` do not reverse identity in B→A travel. `travel_progress` is separate. Recovery holds planned progress and suppresses new calls; measured pose, simulation time, signal phase and potential visibility continue. Explicit Pause freezes simulation but run elapsed time continues. A rescue must stop at the recorded safe point, not any arbitrary on-route pose. Actual movement and planned progress are logged separately.

UI ownership gates driving input, but does not replace the native UI action map. Each text field persists changes through the response boundary; blank submission requires a distinct confirmation action. Response onset is the durable application's authorization to display, not a calibrated pixel/photon onset. First input and submission use accumulated monotonic intervals and corresponding UTC/segment identifiers. Synchronous writes can add UI latency; that is visible and unbenchmarked, not claimed to be perceptually negligible.

## Disposal and bounded buffers

The root disposes input actions, scene provider, presenter callbacks/panel, application and store in that order. A pending native scene load cannot be cancelled: disposal suppresses publication, retains one completion handler and unloads the arriving scene. No repeated-load singleton/listener is left intentionally. Presenter callbacks are detached on rebuild/disposal. Per-object appearances use a shared material plus MaterialPropertyBlock, not cloned material instances.

Telemetry is sampled at5Hz, one row per native frame at most, buffered to25 rows. Missed intervals are counted explicitly. Failed flush retains the batch and causes the native root to stop; it is not silently dropped. Writes are synchronous, not a custom background scheduler. A disposal request during a pending store write cancels at an injection/checkpoint boundary before commit when possible and releases the lease after unwinding.
