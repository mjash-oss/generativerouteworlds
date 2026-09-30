# Known limitations and promotion blockers

**Frozen source candidate, not an accepted or certified executable.** No Unity
editor, C# compiler/managed runtime, native test runner or player was available in
the authoring container. The C# has not been compiled. Do not infer compilability
from source inspection, native API documentation, Python tests, `.meta` files,
package pins or proposed Unity CLI scripts. Native defects may remain.

## Blocking verification and contract gaps

- The approved workbook, complete v3/F00–F11 ownership contract and original
  student-reviewed executable suite were not supplied. Guide-derived
  `SharedRequired` tests are newly authored and **not student approval**. Named
  ownership and unknown external interfaces cannot be reconstructed from faint
  handwriting. Reconcile `docs/DECISIONS_AND_CONFLICTS.md` first.
- Unity 6000.0.62f1 and package pins are proposed targets, not installed versions.
  `packages-lock.json` is an authored candidate lock, **not a Unity-resolved lock**.
  Native importer completion of minimal metadata/settings, package resolution,
  shader retention, input/UIToolkit API bindings and scene YAML require verification
  on a disposable review checkout. Setup checks exact versions and source stamp.
- Edit Mode, Play Mode, C# supplementary NUnit, all five C# mutation kills,
  Windows/Linux/macOS player builds and native player smoke are **NOT_RUN**.
  No executable build, screenshot, human-play result, performance distribution or
  rendered contact-sheet approval is supplied. Logs record the unavailable-tool
  attempts; there is no fabricated editor log or NUnit XML.
- No external person independently reviewed these tests or fixtures in this run.
  Pre-code Python hash/threshold oracles are algorithmically separate from C#,
  not a claim of independent human approval. Synthetic examples are not collected
  data. Five Python record/oracle fault detections are not C# mutation kills.

## Deliberately unsupported capabilities

Production identity/HMAC/authentication, cross-device reconciliation, live Best
HTTP/server transport, Easy Save/legacy migration, EasyRoads geometry import,
production A* solving, NWH vehicle/wheel/force-feedback, iTS traffic, Playmaker
bindings, microphone/transcription and Assays 2/3 are not implemented. No paid
package is referenced or emulated. Unsupported capabilities fail explicitly;
seams describe expected data/lifecycle and do not invent vendor methods.

Normal is the only available fixture gameplay mode. Driving School, Challenge,
passive and FSD have pure gating/policy tests, not complete gameplay. GPS versus
mandatory rescue accounting is represented; there is no production GPS navigation.
Only a stop-line violation has a fixture detector. Other incidents are synthetic
rule inputs. Construction evolution is a reducer with a stub, not an animator.
There is one roadside pulse variant and a dummy cube actor, not a traffic ecology.

The authored 120 m route, fixed encounter count, priors, transition widths,
appearance envelope, signal cycle, score deductions, unlock thresholds and exposure
criterion are proposed QA defaults. No scientific calibration is implied. A general
world generator, terrain builder, traffic demand engine, navigation library and
physics engine are intentionally absent.

## Lifecycle, persistence and exposure boundaries

One profile has one exclusive writer and one current run. The synchronous store
uses a trusted private application root; it is not a hostile-filesystem security
boundary. Path validation and reparse-point checks are not a universal TOCTOU
security guarantee. No institutional identifiers or credentials belong there.

Flushed temporary files plus same-filesystem File.Replace/Move are the selected
protocol. Directory fsync, filesystem/device power-loss guarantees and platform
replacement behaviour have not been tested. Corrupt primaries are rejected,
not silently rolled back. Previous/temp/orphan immutable files are retained;
there is no garbage collector, archival UI, migration or automated rollback.
Failure after replacement requires disk re-read before continuing. Outbox is
bounded (64 pending; 1,024 attempts per item); capacity failure is visible and
never silently drops a payload. Synchronous per-change draft persistence favours
correctness over latency; measured latency/backpressure on real disks is untested.

The JSON text input limit is 16×1024×1024 **UTF-16 code units** in the C# guard, not
an exact byte-size cap. Canonical hashing is candidate-specific (not RFC 8785).
Checksums detect damage, not malicious tampering or authenticity. A real endpoint
requires its own authorization and idempotency contract.

Restore starts a new logical execution segment, excludes downtime and reuses
planned draws. It does not reproduce physics bitwise. Started event calls become
Interrupted and are not automatically replayed. A safe-point rescue is explicitly
dummy movement, distinct from realistic recovery routing. Actual exposure cannot
be frozen just by holding planned progress. Frustum/distance/duration evidence
contains no implemented occlusion or attention measurement. Reuse/reset and visual
safety-envelope tests exist but have not run natively.

## Platform and adoption limits

No Windows, Linux or macOS editor/player build is verified. Unity/.NET Standard,
Input System, UI Toolkit and Unity's Newtonsoft package were preferred over
platform-specific/native plugins; iOS has no dedicated implementation, build,
touch controls, IL2CPP/AOT validation, lifecycle/mobile suspension tests or signing.
The linker-preservation file is a proposal, not evidence of iOS compatibility.

The fixed route solver and catalogue factory are cohesive concrete bindings, not
a universal plugin system. Production world/route adoption needs the small call
sites listed in `docs/ADAPTERS.md` changed and their contracts re-tested. Native
scene/UI behaviour and manual object-envelope/visibility approval are explicit
promotion gates. Do not promote the repository wholesale simply because a source
module or independent artifact test looks correct.
