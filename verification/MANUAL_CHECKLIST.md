# Native/manual review checklist — all NOT_RUN

No reviewer inspected a rendered fixture during this run. No screenshot or
perceptual approval is attached. Record reviewer, date, candidate commit, editor /
player version, OS/hardware, display resolution, build module, input device,
profile/run/segment IDs and actual screenshot/log paths when performing these
checks. Do not edit the frozen candidate or mark approval from source inspection.

| Check | Expected observation / acceptance question | Status |
|---|---|---|
| First import/setup | Resolve pins, inspect importer/settings diff, setup success, no compile error; retain exact resolved lock | NOT_RUN |
| Windows player | Real launch args, usable window/UI, persisted dummy profile and restart | NOT_RUN |
| Linux player | Same native journey; actual graphics enabled | NOT_RUN |
| macOS player | Same native journey; filesystem and focus behaviour | NOT_RUN |
| Identity/menu | DUMMY watermark, alias reroll without scientific change, New versus Resume unambiguous | NOT_RUN |
| Input/focus | W/S/Space/A/D movement; typing/newlines/clicks do not move car; modal owns input | NOT_RUN |
| Route/recovery | A/B, branch, three zones/two passages readable; off-route stop/recovery safe; reverse coordinate meanings consistent | NOT_RUN |
| Appearance grid | 3 classes × 3 U × 3 V samples; modest variation, stable collider, non-overlapping debug families, readable at task distance | NOT_RUN |
| Signal | Authoritative stop/go matches large/spinning versus small/static/overhead; actor never conflicts | NOT_RUN |
| Event/exposure | Pulse legible; duration/frustum/distance logging credible; no claim of attention/occlusion | NOT_RUN |
| Assay | Four exact separate multiline prompts/order, Unicode/quotes/newlines, blank confirmation, duplicate submit, draft restore | NOT_RUN |
| Safe failure | Visible write failure; unsaved text retained; no false completion; corrupt/missing dependency not loaded | NOT_RUN |
| Local-first completion | Inspect envelopes/checksums; completion/reward/outbox consistent before simulated ack | NOT_RUN |
| Restore/outbox | New segment, no extra fare, interrupted-call policy clear; timeout/retry/duplicate receipt all explicitly simulated | NOT_RUN |
| Repeated load/unload | No duplicated listeners, controls, scene objects or input devices | NOT_RUN |
| Frame/storage timing | Record actual configuration/distribution and latency; no unsupported universal FPS requirement | NOT_RUN |
| iOS later | Separate touch/suspend/AOT/platform test plan and approvals; not part of an accepted desktop build | NOT_RUN |

The native Play Mode suite covers automated subsets of these checks. Passing that
suite would not by itself approve readability, perceptual distinctiveness or
scientific defaults. The present run has neither kind of native evidence.
