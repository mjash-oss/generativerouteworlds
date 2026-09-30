using System;
using System.Collections.Generic;
using System.Linq;
using Popmem.Domain;

namespace Popmem.Application
{
    public static class OutboxRules
    {
        public const int Capacity=64; // QA default: pending items only, never silent eviction.
        public static int Pending(IEnumerable<OutboxItem> items) { return items.Count(x=>x.state!=OutboxStatus.Acknowledged); }
        public static void RequireRoom(IEnumerable<OutboxItem> items) { Guard.Require(Pending(items)<Capacity,"outbox-full","acknowledge pending dummy items, then retry; nothing discarded"); }
        public static void CheckReceipt(OutboxItem item,TransportReceipt receipt)
        {
            Guard.Require(receipt!=null,"missing-ack","dummy transport returned no receipt");
            Guard.Require(receipt.simulated,"not-simulated","reference sink accepts simulated receipts only");
            Guard.Require(receipt.payload_id==item.payload_id && receipt.payload_sha256==item.payload_sha256,"ack-mismatch","receipt identity/hash differ from committed payload");
            Guard.Require(receipt.status=="accepted"||receipt.status=="duplicate","ack-status","receipt is not acceptance");
            Guard.Require(receipt.receipt_id==SeedDerivation.Hash(item.payload_id,item.payload_sha256,"dummy-receipt-v1"),"receipt-id","invalid deterministic simulated receipt");
        }
    }
    public enum DummyFailure { None, TimeoutBeforeAccept, TimeoutAfterAccept, Unavailable, CorruptHash, DuplicateAcknowledgement }
    [Serializable] public sealed class DummyAccepted
    { public int schema_version=1; public string payload_id="", payload_sha256=""; public bool simulated=true; }
    // DUMMY TRANSPORT. Same local filesystem, no HTTP, credentials, sockets or server guarantees.
    // Receipt ledger is durable before a reply; timeout-after-accept tests retry deduplication.
    public sealed class DurableDummyTransport : IDataTransport
    {
        readonly IStateStore store;
        public DummyFailure Failure { get; set; }
        public DurableDummyTransport(IStateStore store) { this.store=store; }
        public TransportReceipt Send(string payloadId,string hash,string canonicalPayload)
        {
            Guard.Id(payloadId,"payload_id"); Guard.Hash(hash,"payload hash");
            Guard.Require(JsonRecords.HashText(canonicalPayload)==hash,"payload-corrupt","body does not match the persisted payload hash");
            if(Failure==DummyFailure.Unavailable) throw new ContractException("dummy-unavailable","simulated service unavailable");
            if(Failure==DummyFailure.TimeoutBeforeAccept) throw new TimeoutException("simulated timeout before acceptance");
            string key="sink_"+SeedDerivation.Hash(payloadId,"dummy-sink-key");
            bool duplicate=store.Exists(key);
            if(duplicate) {
                var old=store.Read<DummyAccepted>(key); Guard.Version(old.schema_version,"DummyAccepted");
                Guard.Require(old.simulated&&old.payload_id==payloadId&&old.payload_sha256==hash,"idempotency-conflict","same key, different body; original acceptance preserved");
            } else store.Write(key,new DummyAccepted { payload_id=payloadId,payload_sha256=hash },true);
            if(Failure==DummyFailure.TimeoutAfterAccept) throw new TimeoutException("simulated timeout after durable acceptance");
            return new TransportReceipt { payload_id=payloadId,
                payload_sha256=Failure==DummyFailure.CorruptHash?new string('0',64):hash,
                receipt_id=SeedDerivation.Hash(payloadId,hash,"dummy-receipt-v1"),simulated=true,
                status=duplicate||Failure==DummyFailure.DuplicateAcknowledgement?"duplicate":"accepted" };
        }
    }
    // Native Update supplies clocks; this is a bounded buffer, not a task scheduler.
    // 5 Hz sampling; at most one sample per frame. Missed intervals are counted on the next sample.
    // Flush is synchronous; failure retains the buffer and stops the application at its adapter boundary.
    public sealed class TelemetryBuffer
    {
        public const double PeriodSeconds=.2;
        public const int Capacity=25;
        readonly List<TelemetryRow> rows=new List<TelemetryRow>();
        double next; bool initialized;
        public int Count { get { return rows.Count; } }
        public void Sample(double elapsed,Func<int,TelemetryRow> makeRow,Action<TelemetryChunk> commit)
        {
            Guard.Range(elapsed,0,double.MaxValue,"telemetry elapsed");
            if(!initialized) { next=elapsed; initialized=true; }
            if(elapsed<next) return;
            if(rows.Count==Capacity) Flush(commit); // failed flush cannot silently discard samples.
            int skipped=(int)Math.Min(int.MaxValue,Math.Floor((elapsed-next)/PeriodSeconds));
            next=elapsed+PeriodSeconds; rows.Add(makeRow(skipped));
            if(rows.Count==Capacity) Flush(commit);
        }
        public void Flush(Action<TelemetryChunk> commit)
        {
            if(rows.Count==0) return;
            var chunk=new TelemetryChunk { rows=rows.ToArray() };
            commit(chunk); rows.Clear();
        }
    }
}
