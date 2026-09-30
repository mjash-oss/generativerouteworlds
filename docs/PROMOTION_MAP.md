# Selective review and promotion map

Do not import the whole candidate into production. All C# remains uncompiled and
all native tests NOT_RUN. The final freeze tag belongs to this independent repo;
make a new review branch in a cloned bundle. The user/student owner decides
whether any component satisfies the missing approved shared contract. No named
student ownership has been invented.

## Cohesive commit anchors

| Component | Commit | What it contains |
|---|---|---|
| oracles | `a3c51e7aa23749a84e003d7da530f780d0c50fcb` | Original inputs, decision register, pre-code test plan and seed/assay goldens |
| domain | `ec50207be4805ed45742ba0e2dd7376a743a87cf` | Pure DTO contracts, keyed streams, fixture route/fields, state/scoring/assay reducers |
| application | `4dfcc64ce14617f23dfd54157209e544f9c39994` | Application commands, launch, serializer boundary, validation, local state/outbox |
| native | `8ba412812b7b0369599a5536c000a4b34f54c9a5` | Native fixture, scenes, input/movement, UI, editor setup, proposed package pins |
| tests | `890730bf874e41d7f9a8a0967c4b31ac67930a12` | Provenance-tagged tests, independent tooling, synthetic examples and reproduction scripts |

The final evidence/documentation commit is recorded in the external release
FREEZE.json and tag. Individual component commits are review boundaries, not
claims that each independently compiles. Apply only selected approved files or
cherry-picks on a review branch, respecting dependencies. Preserve `.meta` GUIDs
when importing Unity assets. The first golden expectations are never refreshed
because a later implementation or import fails.

## Suggested order and file index

| Inspect/adopt | Files | Dependencies / tests / replacement points |
|---|---|---|
| 0. Contract and oracles | `provenance/inputs/`, `docs/DECISIONS_AND_CONFLICTS.md`, `golden/`, `verification/TEST_PLAN.md` | Resolve missing workbook/student ownership first. No production code dependency. Independently check key framing/CDF/clock/unit conventions. |
| 1. Scientific DTOs and validators | `Domain/Records.cs`, `Contracts.cs` | No Unity. Review terminology and physical units. `SerializationTests`, invalid-reference/schema/restore cases. Reject unsupported versions rather than invent migration. |
| 2. Deterministic planning and fields | `Domain/Determinism.cs`, `FixtureWorld.cs` | DTOs; the fixed-world catalogue/geometry are candidate bindings. `DeterminismTests`, `RouteAndReducerTests`, independent golden ledger and seed battery. Replace world geometry/route policy with approved owners, not a new general solver. |
| 3. Pure gameplay/assay reducers | `Domain/Reducers.cs` | DTOs and seed IDs. Score/history/mode/signal/call/response tests. Numerical defaults and mode gates require approval. No automatic response interpretation. |
| 4. Durability and validation | `Application/FileStateStore.cs`, `JsonRecords.cs`, `StateValidation.cs`, `OutboxAndTelemetry.cs` | Domain + actual Newtonsoft dependency. Storage/outbox/atomicity/fault tests. Bind legacy/Easy Save only after byte-level semantics and recovery policy are approved. |
| 5. Use cases and ports | `Application/Ports.cs`, `LaunchSettings.cs`, `SessionApplication.cs` | Domain/store/clock. Application/assay + integration-edge tests. Replace development identity and production reconciliation at the documented boundary. Keep one transaction authority. |
| 6. Native adapters | `UnityAdapters/BootstrapRoot.cs`, `NativeSceneProvider.cs`, `NativeInputAndMovement.cs`, `DummyKinematicMover.cs`, `FixedFixture.cs`, `PrimitiveObjectView.cs`, `CubeSignalView.cs`, `NativePulseExecutor.cs`, `FixturePresenter.cs`, `IFixtureHost.cs` | Actual Unity Input System/UI Toolkit/physics. All ten Play Mode templates and native smoke. Replace dummy mover/input, world factory, traffic/events and transport selectively; keep application commands/IDs. |
| 7. Native assets and setup | `Scenes/`, `Resources/`, `Editor/CandidateBuild.cs`, `Packages/`, `ProjectSettings/`, `link.xml` | Native source assembly dependencies; exact source stamp. First import/build requires real editor and reviewed diff. Do not silently rewrite frozen stamp/pins. |
| 8. Tests and adoption evidence | `Tests/EditMode/`, `Tests/PlayMode/`, `scripts/`, `oracles/`, `verification/` | Read `TEST_CATALOG.csv`: 77 method templates, NOT discovered case counts. Standard Unity/NUnit execution is the authority for C#. Preserve oracle provenance, logs and independent failure detections. |

Paths in the table beginning Domain/Application/UnityAdapters/Scenes/Resources/
Editor/Tests are relative to `Assets/Popmem/`. The source stamp and examples are
explicitly versioned candidate data, not a license to silently change a student's
existing world or participant record.

## Minimum promotion gates

Reconcile the approved contract and test provenance; obtain a real Unity import,
resolved package lock and compilation; execute the relevant guide-derived and
added suites; demonstrate the five C# mutation kills on a passing baseline;
build and run the actual desktop player journey with inspected durable output;
review manual appearance/focus/safety/exposure; test target-platform file failure
semantics. Preserve all failures and unsupported states. A Python oracle pass
cannot waive any of these gates. Student adoption can be narrower than the full
candidate, but must retain that component's relevant contract and failure tests.

Every vendor seam is described in `ADAPTERS.md` with input/output, units, main-thread
expectations, lifecycle and failure/cancellation. In particular, fixed route query
and class factory are concrete small bindings to replace, not a hidden universal
navigation/assets framework. No live vendor API, production endpoint or account
is necessary for this review.
