# Schema, units and reproducibility

All DTOs and field defaults are in `Domain/Records.cs`; semantic validation is in `Domain/Contracts.cs` and `Application/StateValidation.cs`. All schemas are version1. Public fields are required even when their value is an allowed null (for example, a checkpoint before the first run). JSON.NET rejects unknown fields; the thin reader also rejects missing fields, duplicate property names, trailing JSON, incompatible versions and nonfinite numeric values. There is no migration and no legacy import alias without an actual legacy format.

## Record meanings

| Record | Identity and scope | Important semantics |
|---|---|---|
| ParticipantState | Full 256-bit dummy participant key | Nine-digit display code is not unique/authentication. Alias nonce is independent. Earnings, accepted runs, counted study sessions, explicit day history, unlock and checkpoint reference persist together. |
| WorldManifest | Fixed world ID/version plus canonical hash | Directed graph, A→B route, separate reverse edges, zones/passages/priors/sites, safe checkpoints, controls, catalogue/envelope version. `scene_sha256` is a documented authored-source-set stamp, not an imported scene binary or rendered image hash. |
| DayManifest | Explicit study day ID and ordinal; not a calendar date | Stable day root, context labels, neutral global/per-zone traffic/activity factors, prior references. Same world/day ID cannot change ordinal/settings; two day IDs cannot silently reuse an ordinal. |
| DriveManifest | New run ID; base content hash | Scientific `content` includes immutable world/day parents, direction, session/slot, exact object/event/signal calls, trigger windows and seed ledger. Overlay is outside scientific content. |
| ObjectCall / ObjectInstanceManifest | `call_id` planned occurrence; `identity_id` entity; `instance_id` realization | Frozen two-axis appearance, class, pose, episode key, source priors/weights/coordinate and realized draw. Runtime instance is run/segment-specific and copies its call. Unity instance IDs are never persisted. |
| EventCall / EventInstanceManifest | Planned variant and actor identity; realized segment | Preconditions, window/site, duration/action parameters, safety/exposure/persistence policy, actual instance/pose. Only pulse is executable; the other documented descriptors return unsupported. |
| ProbeManifest | Assay/prompt version and exact order | Saved before display. Four literal prompts; no interpretation/scoring/AI/audio capture. Free recall has no selected target refs. |
| CheckpointState | Immutable manifest refs, run and segment | Phase, safe/actual pose, canonical and travel progress, calls, realizations, exposure, incident/score state, drafts/responses, persistent event state, clocks, sequence and telemetry refs. |
| ResultPayload / OutboxItem | Stable result ID and hash | Immutable completed result; persisted attempt history; simulated receipts never claim a server acknowledgement. |

Distances, graph lengths, lateral distance, positions and context widths use metres; speeds use m/s; yaw uses degrees. Time intervals use seconds, UTC fields use ISO8601 round-trip timestamps, earnings use integer cents. Appearance coordinates are normalized [0,1]; class probabilities have tolerance1e-12 on a sum of1 and cannot be negative/nonfinite. IDs are safe bounded ASCII identifiers. Store keys are separately restricted to lowercase alphanumeric, underscore and hyphen, at most96 characters. Response text is a value, never a filename or code expression.

## Canonical scientific payload

JSON.NET is the serializer; no handwritten general deserializer is used. Canonical hash input is UTF8 without BOM. Object keys are sorted ordinally, arrays retain their specified order, strings use JSON escapes with non-ASCII characters escaped, finite doubles use invariant `G17` with lowercase `e`, and either signed zero is `0`. Integers are invariant decimal; null and booleans use JSON literals. No pretty whitespace is hashed. This is a **candidate-specific encoding, not a claim of RFC8785 compliance**. Invalid/lone-surrogate seed strings fail UTF8 encoding; Unicode is not normalized. Scientific keys/field names are ASCII.

Storage envelopes contain schema version, record type, exact canonical `payload_json` and its SHA256. Content-addressed keys are `<kind>_<hash>`. Checkpoints must resolve the exact saved world/day/drive/probe, not another scene or newly planned replacement. A run wrapper's hash changes when its run ID changes; its base scientific content hash does not. Wall timestamps never enter that base. The hand canonical vector is tested separately from the committed seed fixtures.

The scene source stamp has its own BE32 name/content framing, documented with every constituent file in `provenance/FIXTURE_SOURCE_STAMP.json`. `CandidateBuild.VerifyStamp` rejects source drift. It is not a native import/build certificate. Metadata and package/editor provenance are recorded separately; the full frozen Git tree identifies the complete source candidate.

## Independent stream encoding

`H(parts...) = SHA256(concat(BE32(length(UTF8(part))) || UTF8(part)))`, with `popmem.seed.v1` inserted as the first part. There is no delimiter ambiguity, implicit string hash, locale dependence or global mutable RNG. `Uniform(key)` takes the high53 bits of the digest's first64 bits and divides by2^53, yielding [0,1).

```text
participant_root = H("QA-001", "dummy-profile")             # DUMMY; no secret/HMAC
 day_root        = H(participant_root, world_id, day_id, "day")
 base_drive      = H(day_root, session_id, content_slot, "drive")
 class_key       = H(base_drive, call_id, "class")
 identity_root   = H(participant_root, world_id, identity_id)
 appearance_u    = Uniform(H(identity_root, "appearance/u"))
 appearance_v    = Uniform(H(identity_root, "appearance/v"))
 behaviour_key   = H(base_drive, call_id, "behaviour")
 signal_key      = H(base_drive, signal_id, "signal")
 event_key       = H(base_drive, event_id, "event")
 overlay_key     = H(base_drive, overlay_id, "overlay")
```

Aliases derive only from participant key, nonce and `alias`. The first candidate identity is `persistent-<drawn class>`; anonymous IDs include base drive and call. A recurring identity's root excludes session/day. The test-only appearance salt exercises a new appearance stream without moving class/event/behaviour keys. It is not a runtime launch setting.

The source random selector uses explicit cumulative thresholds; zero-probability bins are never selected. The last positive bin owns only a tolerated rounding remainder. The fixed test battery is `battery-00000`…`battery-08191`; the exact names/digests/draws are published in the evidence CSV. A six-object single drive is not judged against population frequencies. Different independent sessions use distinct slots; deliberately yoked executions reuse the specified content inputs. Same base seeds in reverse do not reverse world identity, although direction is recorded and therefore changes the scientific content payload.

## Explicit QA conventions awaiting approval

Three colour families remain yellow/blue/green. U maps industrial scale to.85–1.15, other classes to.9–1.1; V maps brightness to.65–.95 of each class colour. Visual-child transforms change; safety box stays1.8×1.7×2.4m. Numeric bounds do not establish perceptual distinctiveness.

Linear passage width is full ramp width. Sigmoid width is10–90%; midpoint and half-width offsets yield.5,.1,.9. Step has declared width0, never division by zero. Spatial class mixtures use convex zone weights; simulation-clock context functions remain pure capability but native scenery stays fixed daylight/clear. Unsupported functions/intensity changes reject explicitly.

Reference scoring uses the fixed version table in `ScorePolicy`; the native fixture binds that table, not an unversioned operator slider. Pure scoring accepts policy parameters for tests. Changing deployed weights requires a new policy version/contract approval. Stop-rule integration is real fixture logic; speed/collision penalties are synthetic inputs only. No travel-speed or shortest-duration reward is implemented.
