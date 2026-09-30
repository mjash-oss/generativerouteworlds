# Acceptance summary — frozen review candidate, native acceptance blocked

**Decision: NOT ACCEPTED FOR EXECUTION OR PRODUCTION PROMOTION.**
The requested source candidate and review package were authored and frozen. The
native compile/run acceptance target was **not achieved**: no Unity editor,
C# compiler or managed runtime was present, and the public package-host check
failed. This is not an executable delivery or a claim that the C# compiles.
The full approved workbook and original student-reviewed tests were also absent.

The guide explicitly separates unavailable native execution from passing native
tests (p1, p11–13). This report retains that distinction rather than substituting
source inspection or Python results. See `KNOWN_LIMITATIONS.md` and the external
release `FREEZE.json` for freeze identity and blockers.

## What actually ran

| Check | Actual result | Evidence / scope |
|---|---|---|
| Python stdlib artifact suite, final run | **13/13 passed**, exit 0 | `logs/artifact-tests-final.log`; input/golden hashes, independent encoding/boundaries, source stamp, metadata/assembly/package-pin consistency, native asset structure, test provenance, synthetic example references. Not C# execution. |
| Python script syntax and Git diff checks | Passed | `logs/final-source-checks.log`; Python compileall and `git diff --check`, not C# compilation. Golden blobs unchanged from first commit. |
| Independent categorical reference battery | **3/3 prior checks passed** | `logs/independent-oracles-01/stochastic.json`; Python SHA/selector only. N=8,192 per prior, fixed published seed set, unchanged pre-code tolerance. |
| Independent injected record/oracle faults | **5/5 detected** | `logs/independent-oracles-01/fault-detection.json`; Python checks reject stream coupling, missing fourth submission, duplicate fare, corrupt envelope and mismatched acknowledgement. Not C# mutation kills. |
| Source mutation anchors | Five specifications matched unique source anchors | Source preflight only. Matching source strings is expressly **not** fault-detection or kill evidence. |
| Input/environment/tool discovery | Executed | `provenance/environment.json`, `logs/environment-capture.log`, `logs/tool-discovery-and-network.log`. No secret-bearing full environment dump. |

The initial Python suite log is also retained; two runs of the same 13 tests do
not become 26 distinct tests. The independent example checker validates
**synthetically authored** records, not actual movement, visibility, response
capture or transport. No seed rerolling or golden refresh was used.

### Fixed stochastic results

Protocol was committed before C# source: three classes, per-prior family error
budget 10^-6, epsilon = sqrt(log(6/10^-6)/(2×8192)) = **0.03086409183413025**.
This is a conservative QA check under the stated independent-draw model, not a
proof of the keyed pseudo-random implementation's independence.

| Prior | Counts in class order | Largest absolute frequency error |
|---|---|---|
| [1, 0, 0] | 8192 / 0 / 0 | 0 |
| [1/3, 1/3, 1/3] | 2724 / 2725 / 2743 | 0.0015055338541666852 |
| [.90, .09, .01] | 7308 / 806 / 78 | 0.008388671875000003 |

The complete battery CSV SHA-256 is
`6f6f2cfcef25d707f31c0e38ae5a034def5b6f9a41e563b1d4e9898fb5ad70a9`.
The separate C# distribution test has **not run**.

## What did not run

| Native/managed layer | Status | Reason / evidence |
|---|---|---|
| Unity import, package resolution and setup | **NOT_RUN** | Editor executable absent; `logs/setup-attempt-final/result.json` |
| C# compilation and supplementary managed NUnit | **NOT_RUN** | No dotnet/Mono/C# compiler; `logs/managed-attempt-final/result.json` |
| Unity Edit Mode | **NOT_RUN** | `logs/edit-attempt-final/result.json` |
| Unity Play Mode and native UI/input/scene checks | **NOT_RUN** | `logs/play-attempt-final/result.json` |
| Windows / Linux / macOS player builds | **NOT_RUN** | `logs/build-{windows,linux,macos}-attempt-final/result.json` |
| Standalone player journey and output inspection | **NOT_RUN** | No built player; `logs/player-attempt-final/result.json` |
| Five actual C# code mutations | **NOT_RUN: 0 killed, 0 executed** | No native baseline; `logs/csharp-mutations-attempt-final/campaign.json` |
| Manual controls/visual/perceptual review | **NOT_RUN** | No rendered screenshots or reviewer approvals; `MANUAL_CHECKLIST.md` |
| Native frame/storage performance and iOS | **NOT_RUN** | No native measurements/build; `PERFORMANCE.json` |

`logs/final-native-attempts.json` records actual commands, wrapper hashes and exit
77. All attempts stopped before launching a compiler/test/player process. These
are actual attempt logs, **not editor output, build reports, NUnit XML or test
failures**. No unavailable test is relabelled skipped or passed.

## Authored implementation and tests

The source has pure Domain, Application, native UnityAdapters and Editor
assemblies, plus Edit/Play Mode test assemblies. It includes a compact authored
route/branch/three-zone fixture, deterministic manifests and named streams,
three primitive class envelopes, one shared right-of-way signal, one pulse event,
call/exposure/history records, local-first journal/checkpoints, dummy outbox,
keyboard/kinematic movement and the exact four separate multiline text prompts.
Native services are real source dependencies, not fake Unity libraries.

There are **77 NUnit/Unity method templates**: **67 Edit Mode**, **10 Play Mode**;
**52 SharedRequired** and **25 AstraAdded**. Template counts are not native
runner-discovered test-case counts: parameterized methods expand later. All
carry requirement and oracle provenance. SharedRequired denotes newly authored
guide-derived checks, not the missing original student suite or independent
student approval. `TEST_CATALOG.csv` and `REQUIREMENTS_TRACEABILITY.csv` list
source, oracle, implementation scope, execution status and result links.

The independent seed vectors/assay fixtures were committed before C# in
`a3c51e7aa23749a84e003d7da530f780d0c50fcb`. They remain byte-identical to that
commit. `VERIFIED_SOURCE_MANIFEST.json` records the source/tool bytes present
at final checks. `REPAIR_LOG.md` identifies source-inspection repairs separately
from executed evidence; no test was weakened or expected snapshot auto-updated.

## Boundary and approval decisions

All identity/movement/transport substitutes are marked DUMMY. No paid asset,
production repository/remote, participant data, credential, real server request,
AI response interpretation or procedural environment generator is included.
Windows/Linux/macOS are targets, not verified platforms. iOS compatibility is a
library/design preference with a proposed preservation file, not an iOS claim.

Proposed editor/package pins and the hand-authored lock require real resolution.
All scientific QA defaults, incomplete ownership information and conflicting
sketch assumptions remain listed in `docs/DECISIONS_AND_CONFLICTS.md`. Third-party
bindings, full driving school/modes/event vocabulary, legacy migration and real
endpoint guarantees remain explicit seams. No source component is automatically
promoted by this freeze.

## Reviewer entry and completion criteria

Start at `REVIEW_START_HERE.md`, then `docs/DATAFLOW.md` for one trace and
`docs/PROMOTION_MAP.md` for component commits. Clone the Git bundle into a new
review checkout and preserve the frozen tag. Native acceptance requires a real
import/compile, relevant NUnit/Unity suites, demonstrated C# mutation kills,
actual desktop build/player output, filesystem fault checks and manual review,
plus reconciliation of the missing approved contract. The present package is
ready for **source review only**, not participant use.
