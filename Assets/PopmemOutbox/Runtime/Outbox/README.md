# F10 local outbox

Copy `Runtime/Core`, `Runtime/Storage` and `Runtime/Outbox`, including `.meta` files, into the maintained Unity project. The pure outbox assembly has no dependency on the experiment planner, fixture application, Launch scene, report, assay, or Playmaker. Keep the existing Newtonsoft JSON package version. `Outbox/Unity` is an optional adapter assembly: omit that subfolder when only C# is needed.

`LocalOutbox` accepts caller-owned records, persists immutable canonical payloads and a queue journal, and sends one pending item when explicitly requested. It neither decides that a drive is complete nor awards earnings. No send occurs automatically; no production endpoint or credentials are supplied.

## Minimal C# connection

```csharp
using Popmem.Application;
using Popmem.Runtime.Outbox;

// store and clock are supplied by the Golden World setup component.
var queue = new LocalOutbox(store, clock, "golden_outbox");
queue.EnqueueJson("result-run-42", "{\"run_id\":\"run-42\",\"complete\":true}");
// Returns true only after a validated receipt has been committed locally.
bool acknowledged = queue.FlushOne(transport);
```

`Enqueue<T>` canonicalizes a typed record. `EnqueueJson` accepts a JSON object or array, rejects duplicate keys and trailing content, sorts object keys and preserves array order through the shared canonical writer. Canonical payload text is limited to 1 MiB. Re-enqueuing an identical ID and body returns false and leaves the original item intact, including after acknowledgement. Reusing an ID with different content raises `idempotency-conflict`.

The default validator accepts only the existing deterministic **simulated** receipts. Supply `IReceiptValidator` explicitly for an approved real transport; the dispatcher always verifies ID, body hash, accepted/duplicate status and receipt simulation mode before invoking that validator. A production validator must verify the actual server acknowledgement and its receipt identity. Setting `simulated=false` alone is not verification. Use a separate journal/store for live data rather than changing an existing dummy queue's interpretation.

## Playmaker connection

1. Add `LocalOutboxComponent` to an explicitly referenced GameObject.
2. From the scene setup script call `component.Initialize(store, clock, transport, "golden_outbox")`, or `Bind` a caller-owned queue.
3. Set `payloadId` and `payloadJson`, then invoke `Enqueue` with Playmaker's Call Method action. Connect `queued` to the next FSM event.
4. Invoke `FlushOne` when local upload/retry is appropriate. Connect `acknowledged`, `failed`, and `idle` to separate FSM events. `failed` supplies a diagnostic code, never payload contents.
5. On a durability stop, resolve the filesystem issue and invoke `Restore` before retrying. `LastError` is readable from the component.

There is no Playmaker assembly dependency or invented vendor action API. UnityEvents are public Inspector fields. Bind listeners before initialization if the FSM needs the initial `ready` event. Sending remains synchronous on the store's owner thread. A production asynchronous transport needs a separate adapter that retains the same durable ordering and marshals journal updates back to the owner thread.

## Atomic completion in an existing application

An assay state and a standalone queue are separate transactions. If a host needs completion, earnings and queue intent to commit atomically, keep those records in the host's single journal and use `OutboxDispatcher` with its snapshot, transaction and payload-loading delegates. The supplied fixture uses that path. Do not enqueue first and independently award earnings while claiming that the two writes are atomic.

```csharp
var dispatcher = new OutboxDispatcher();
dispatcher.FlushOne(
    () => host.Snapshot().outbox,
    change => host.Commit(next => change(next.outbox)),
    item => host.LoadCanonicalPayload(item),
    clock, transport);
```

The example's `host` methods describe the required host seam, not supplied concrete methods. A transaction must clone current authoritative state, apply the delegate, commit successfully, and only then publish it to `Snapshot`. The fixture's `SessionApplication.FlushOne` is a concrete implementation.

## Guarantees and boundaries

A send attempt is durable before calling the transport. A timeout after remote acceptance remains pending; retry uses the same ID, exact body and hash. Restarted `Sending` attempts are marked `interrupted-unknown-outcome` before the next attempt. Receipt failures retain the item. Write failures stop further queue commands until validated restore, including failures reported after replacement. Snapshots are defensive copies, and transport callback reentrancy is rejected.

Capacity is 64 pending items, with at most 1,024 attempts per item. Neither limit silently evicts data. Acknowledged items and payloads remain on disk for review; this is not a bounded archival service. Archival and production retention policy are host responsibilities. A single store may hold several module journals, but each journal key needs one owner and must not collide with another host record. The module never disposes the injected store.

The default `FileStateStore` retains its original dummy-root convention, checksums, exclusive lease and explicit failure behaviour. It does not claim universal filesystem power-loss guarantees. Server deduplication and authenticated acceptance remain transport responsibilities.

Retained queue history is capped at 1,024 items (including acknowledged records), separately from the 64 pending-item cap. New intent stops explicitly at that bound; reviewed archival is host/operator work and no records are silently evicted.
