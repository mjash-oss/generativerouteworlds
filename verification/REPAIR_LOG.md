# Bounded-run inspection and repairs

This log distinguishes manual source repair from executed-test feedback.
**No C# compiler or Unity test failed and then passed here, because neither ran.**
Independent artifact/oracle results are retained in their actual logs. No golden
fixture was regenerated or numeric tolerance relaxed to produce those results.

## Source inspection repairs made before the final source freeze

- Restricted project-wide `InputSystem.actions` assignment to Editor setup;
  runtime input ownership stays with native actions/UIToolkit.
- Corrected assembly references to Unity's supported `Newtonsoft.Json.dll` form;
  removed speculative/unavailable vendor/performance dependencies. These changes
  still require Unity assembly resolution and compilation.
- Added explicit full-record shape/required-field checks, array-shape rejection,
  exact schema and manifest references, first-input segment provenance, and
  same-day identity/ordinal conflict checks. Failing input cannot quietly become
  default-valued scientific state.
- Preserved the previous plan/clock on a rejected NewRun, and made uncertain
  profile-write outcomes block commands until a committed disk re-read. Completion,
  earnings and outbox now share the profile transaction authority.
- Tightened safe rescue to the recorded safe pose and low speed. Unexpected native
  scripted-driver recovery now fails the smoke/integration path instead of being
  hidden by an automatic teleport.
- Kept unsaved native TextField text visible on write failure. Added actual native
  focus/button tests and a public host seam so tests do not invoke production
  directories or private Bootstrap internals.
- Strengthened appearance tests with observed MaterialPropertyBlock values and
  fixed collider constants, rather than only reading the same cached property.
  Scene lifecycle tests wait for published callback/error, not just operation
  completion, with bounded deadlines and disposal checks.
- Independently authored schema illustrations, marked synthetic, then added a
  C# deserialization/validation test (NOT_RUN) and a separate Python envelope/
  reference integrity check (executed). Source-stamp generation is explicitly
  source identity, not a golden-output refresh or proof of native import.
- Tightened verification wrapper checks: nonzero/compile errors/missing or skipped
  cases cannot pass; managed TRX requires all executed cases Passed; a native build
  marker alone is insufficient without its requested artifact; smoke evidence
  must declare native-scripted scope and match the completed journal.

These were reasoning/source-review changes. The package does not present them as
compiler diagnoses or executed C# regression results. The five C# mutation edits
are stored as a campaign specification, not applied to the delivered source.

## Actual local execution

Tool discovery and package-host reachability are recorded. Setup, Edit Mode,
Play Mode, supplementary managed tests, three desktop builds, player smoke and
C# mutation campaign all returned NOT_RUN/77 before a test/compiler process began.
The Python stdlib artifact suite passed on its initial run and was rerun after
review changes. Independent fixed-seed categorical checks passed their unchanged
precommitted tolerance. Five injected record/oracle faults were detected by the
independent Python checker. Neither result exercises C# or native Unity.

Final logs preserve exit codes and exact scopes. Pre-code golden files and their
first-commit blobs are checked unchanged. Final Git diff/status, bundle and release
hash checks are captured separately at freeze; no expected fixture update is
part of any test or repair script.

## Packaging check correction before tag creation

The first staged `git diff --cached --check` reported 8,193 CRLF end-of-line
whitespace warnings in the exact recorded seed-battery CSV (exit 2). Full actual
output is preserved in `logs/freeze-whitespace-check-initial.log`. No source,
seed, draw, expected result or data byte was changed. Evidence attributes now
preserve raw bytes and explicitly recognize CR at end of line, while keeping
other whitespace checks. This is a packaging-format correction, not a weakened
scientific test. The final staged check is recorded separately.
