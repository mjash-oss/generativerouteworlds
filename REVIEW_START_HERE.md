# POPMEM Astra v4 — reviewer entry point

**Frozen source candidate; native acceptance is BLOCKED.** No C# compiler, managed runtime or Unity editor was available in the authoring environment. The C# source, scene import, package resolution, Edit Mode, Play Mode and desktop player builds are **NOT RUN**, not passes. The original approved workbook and student-written tests were not supplied. See `verification/ACCEPTANCE.md` before adoption.

## Five-minute orientation

Start with `docs/DECISIONS_AND_CONFLICTS.md`, then `docs/ARCHITECTURE.md` and the traced journey in `docs/DATAFLOW.md`. Inspect Domain → Application → native adapters, in that order. The exact original inputs and SHA256 hashes are under `provenance/`; the first Git commit contains the independent seed/prompt fixtures before implementation. No production repository or remote is configured.

The small world is authored explicitly: 120 m A–B route, one branch, three zones, two transition passages, six sampled roadside candidates, one stop/go control and one pulse event. `FixedFixture` realizes this fixed geometry with Unity primitives. **It is not a procedural terrain/city/road generator.** `Launch.unity` contains the composition root; `Fixture.unity` contains one native fixture root.

## Run on a disposable review checkout

Use the supplied Git bundle for history/selective adoption. Check out the tag, then create a review branch; do not modify the frozen tag or a production checkout. A source ZIP can also be opened independently, but the mutation campaign requires Git history.

Proposed toolchain: **Unity 6000.0.62f1**, Input System **1.14.2**, Unity Test Framework **1.4.6**, Unity Newtonsoft JSON **3.2.2**. Install the relevant desktop build module. `Packages/packages-lock.json` is a hand-assembled, dependency-pinned candidate lock, **not Unity-resolved evidence**. First import may complete GUID-only importer metadata. Review and retain that diff; do not call it a clean import in advance.

Commands use Python 3.9+ and new output directories; logs are never overwritten:

```sh
python scripts/verify.py setup --unity "/absolute/path/to/Unity" --out "../qa-results/setup-01"
python scripts/verify.py edit  --unity "/absolute/path/to/Unity" --out "../qa-results/edit-01"
python scripts/verify.py play  --unity "/absolute/path/to/Unity" --out "../qa-results/play-01"
python scripts/verify.py build --unity "/absolute/path/to/Unity" --platform linux --out "../qa-results/build-linux-01"
python scripts/verify.py smoke --player "../qa-results/build-linux-01/RouteMemory" --out "../qa-results/player-linux-01"
```

For Windows use `--platform windows`, then `RouteMemory.exe`. For macOS use `--platform macos`, then the actual executable produced under `RouteMemory.app/Contents/MacOS/` (inspect that directory rather than assuming its filename). `scripts/run.ps1` and `run.sh` forward the same arguments. `UNITY_EDITOR` may supply the editor path. No `-nographics` is allowed for the Play Mode or player evidence commands. Exit 77 means **NOT_RUN**. Test failures, skipped tests, absent XML, compiler errors and missing completion markers are non-success.

In the editor, run **POPMEM → Validate and configure fixed fixture**, open `Assets/Popmem/Scenes/Launch.unity`, and enter Play Mode. W accelerates; S/Space brakes; A/D steers. New run → Begin driving → drive to B → Finish → report → Assay 1 → four separate submissions → Complete and queue → Simulate acknowledgement. The branch offers an explicitly dummy safe-point rescue. The appearance-grid button pauses for manual review. Use CLI `--qa-direction BtoA` for reverse. Every QA CLI flag takes a value. JSON launch settings are a **full document**, not a partial merge; see `examples/synthetic-v1/launch.json`.

Use a new `--qa-profile QA-...` when testing another candidate version. The default is `QA-001`; incompatible existing records are preserved and rejected, not overwritten. The smoke script always supplies a fresh dummy ID. All local data are under `Application.persistentDataPath/PopmemDummyQA/<full-key>/`. Never supply actual participant identity or research responses.

## Evidence and promotion

`verification/TEST_CATALOG.csv` lists every authored C# test template, requirement and oracle. `SharedRequired` means newly derived from the supplied guide, **not the missing original student suite or independent student approval**. `verification/REQUIREMENTS_TRACEABILITY.csv` separates source implementation from execution. Logs are under `verification/logs/`.

The Python checks can be rerun without Unity:

```sh
python -m unittest discover -s oracles -p test_artifacts.py -v
python scripts/oracle_evidence.py --out "../qa-results/independent-oracles-02"
python scripts/mutation_campaign.py --unity "/absolute/path/to/Unity" --out "../qa-results/csharp-mutations-02"
```

The first two commands check **artifact/oracle consistency only**, not C# correctness. The third requires a passing native baseline and runs five actual C# mutations in disposable worktrees; compiler failures do not count as killed mutants. Native full traversal fails on an unexpected wrong turn instead of hiding it with automatic recovery.

Adopt selectively using `docs/PROMOTION_MAP.md`. Identity, movement and transport reference implementations are explicitly **DUMMY**. Production identity, EasyRoads, A*, NWH, iTS, Playmaker, Easy Save and Best HTTP are integration work, not completed capabilities. Review these interfaces and lifecycle/failure rules in `docs/ADAPTERS.md` before binding a vendor package.

The external `FREEZE.json` in the release records the exact final commit/tag/tree, clean status and artifact digests without a self-referential commit hash inside that commit.
