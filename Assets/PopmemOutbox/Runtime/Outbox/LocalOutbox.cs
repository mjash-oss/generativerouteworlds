using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Runtime.Outbox
{
    [Serializable] public sealed class LocalOutboxJournal
    {
        public int schema_version=1;
        public long revision;
        public List<OutboxItem> items=new List<OutboxItem>();
    }
    [Serializable] public sealed class LocalOutboxPayload
    {
        public int schema_version=1;
        public string payload_id="",canonical_json="";
    }

    // Caller owns the store and clock. No planner, run lifecycle, Unity object or remote endpoint.
    // One owner thread; one LocalOutbox instance per journal key. Do not reuse an application key.
    public sealed class LocalOutbox : IDisposable
    {
        readonly IStateStore store;
        readonly IClock clock;
        readonly string journalKey;
        readonly IReceiptValidator validator;
        readonly OutboxDispatcher dispatcher=new OutboxDispatcher();
        LocalOutboxJournal journal;
        bool blocked,disposed;
        public bool DurabilityStopped { get { return blocked; } }
        public LocalOutbox(IStateStore store,IClock clock,string journalKey="local_outbox",IReceiptValidator validator=null)
        {
            Guard.Require(store!=null&&clock!=null,"outbox-binding","store and clock are required");
            Guard.Require(journalKey!=null&&System.Text.RegularExpressions.Regex.IsMatch(journalKey,@"^[a-z0-9][a-z0-9_-]{0,95}\z"),"outbox-key","safe dedicated journal key required");
            this.store=store;this.clock=clock;this.journalKey=journalKey;this.validator=validator??new SimulatedReceiptValidator();
            if(store.Exists(journalKey)) Restore();
            else { journal=new LocalOutboxJournal();store.Write(journalKey,journal); }
        }
        public LocalOutboxJournal Snapshot() { EnsureAlive(); return JsonRecords.Copy(journal); }
        public bool Enqueue<T>(string payloadId,T payload) { return EnqueueCanonical(payloadId,JsonRecords.Write(payload)); }
        public bool EnqueueJson(string payloadId,string json) { return EnqueueCanonical(payloadId,Canonicalize(json)); }
        bool EnqueueCanonical(string payloadId,string body)
        {
            Ensure();Guard.Require(!dispatcher.IsDispatching,"outbox-reentrancy","cannot enqueue from a transport callback");
            Guard.Id(payloadId,"payload_id");
            Guard.Require(body.Length<=1024*1024,"outbox-payload-size","payload exceeds 1 MiB of canonical JSON text");
            string hash=JsonRecords.HashText(body);
            var previous=journal.items.SingleOrDefault(x=>x.payload_id==payloadId);
            if(previous!=null) {
                Guard.Require(previous.payload_sha256==hash,"idempotency-conflict","same payload ID has different content; original retained");
                return false;
            }
            OutboxRules.RequireRoom(journal.items);
            var payload=new LocalOutboxPayload { payload_id=payloadId,canonical_json=body };
            ManifestRef reference;
            try { reference=ImmutableRecords.Put(store,"outbox_payload",payloadId,payload); }
            catch { blocked=true;throw; }
            Transact(items=>items.Add(new OutboxItem { payload_id=payloadId,payload_sha256=hash,payload=reference }));
            return true;
        }
        public bool FlushOne(IDataTransport transport)
        {
            Ensure();return dispatcher.FlushOne(()=>Snapshot().items,Transact,LoadPayload,clock,transport,validator);
        }
        public void Restore()
        {
            EnsureAlive();Guard.Require(!dispatcher.IsDispatching,"outbox-reentrancy","cannot restore during a send");
            // A failed restore must not leave a stale in-memory journal writable.
            blocked=true;
            var restored=store.Read<LocalOutboxJournal>(journalKey);
            Validate(restored);journal=restored;blocked=false;
        }
        void Transact(Action<List<OutboxItem>> mutation)
        {
            Ensure();var next=JsonRecords.Copy(journal);mutation(next.items);checked { next.revision++; }
            try { store.Write(journalKey,next); }
            catch { blocked=true;throw; }
            journal=next;
        }
        string LoadPayload(OutboxItem item)
        {
            var payload=ImmutableRecords.Get<LocalOutboxPayload>(store,item.payload,"outbox_payload");
            Guard.Version(payload.schema_version,"LocalOutboxPayload");
            Guard.Require(payload.payload_id==item.payload_id&&payload.canonical_json!=null&&JsonRecords.HashText(payload.canonical_json)==item.payload_sha256,"payload-corrupt","payload identity/hash mismatch");
            return payload.canonical_json;
        }
        void Validate(LocalOutboxJournal value)
        {
            Guard.Require(value!=null&&value.items!=null,"outbox-journal","journal/items required");
            Guard.Version(value.schema_version,"LocalOutboxJournal");Guard.Require(value.revision>=0,"outbox-revision","revision must be nonnegative");
            Guard.Require(value.items.All(x=>x!=null),"outbox-item","null queue item");
            Guard.Require(value.items.Count<=OutboxRules.MaximumRetainedItems,"outbox-limit","retained queue history exceeds its supported bound");
            Guard.Unique(value.items.Select(x=>x.payload_id),"payload_id");
            Guard.Require(OutboxRules.Pending(value.items)<=OutboxRules.Capacity,"outbox-full","journal exceeds pending capacity");
            foreach(var item in value.items) {
                Guard.Hash(item.payload_sha256,"payload hash");Guard.EnumValue(item.state,"outbox state");Guard.Reference(item.payload,"outbox_payload");
                Guard.Require(item.payload.id==item.payload_id,"payload-reference","reference identity differs");
                Guard.Require(item.attempts!=null&&item.attempts.Count<=OutboxRules.MaximumAttempts,"outbox-attempts","invalid attempt list");
                for(int i=0;i<item.attempts.Count;i++) {
                    var attempt=item.attempts[i];
                    Guard.Require(attempt!=null&&attempt.ordinal==i+1&&!string.IsNullOrWhiteSpace(attempt.started_utc)&&attempt.completed_utc!=null&&attempt.result!=null,"outbox-attempt","invalid attempt history");
                    Guard.Require(i==item.attempts.Count-1||attempt.completed_utc!="","outbox-attempt","only final attempt may be unresolved");
                }
                Guard.Require(item.state!=OutboxStatus.Sending||(item.attempts.Count>0&&item.attempts.Last().completed_utc==""),"outbox-attempt","sending requires unresolved final attempt");
                Guard.Require(item.state!=OutboxStatus.Pending||item.attempts.Count==0||item.attempts.Last().completed_utc!="","outbox-attempt","pending item cannot have an unresolved attempt");
                if(item.state==OutboxStatus.Acknowledged) {
                    Guard.Require(item.attempts.Count>0&&item.attempts.Last().completed_utc!="","outbox-attempt","acknowledged item requires completed attempt");
                    OutboxRules.CheckReceiptIdentity(item,item.receipt);
                    Guard.Require(item.receipt.simulated==validator.Simulated,"receipt-mode","receipt mode differs from validator");
                    validator.Validate(JsonRecords.Copy(item),JsonRecords.Copy(item.receipt));
                } else Guard.Require(item.receipt==null,"outbox-receipt","pending item cannot claim a receipt");
                LoadPayload(item);
            }
        }
        static string Canonicalize(string json)
        {
            Guard.Require(json!=null&&json.Length<=1024*1024,"outbox-payload-size","null or >1 MiB JSON text");
            try {
                using(var input=new StringReader(json))
                using(var reader=new JsonTextReader(input) { DateParseHandling=DateParseHandling.None,FloatParseHandling=FloatParseHandling.Double,MaxDepth=64 }) {
                    var token=JToken.Load(reader,new JsonLoadSettings { DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error });
                    Guard.Require(!reader.Read(),"trailing-json","extra JSON content");
                    Guard.Require(token.Type==JTokenType.Object||token.Type==JTokenType.Array,"outbox-payload-shape","payload must be an object or array");
                    return JsonRecords.Write(token);
                }
            } catch(JsonException) { throw new ContractException("invalid-json","invalid or duplicate payload fields"); }
        }
        void EnsureAlive() { if(disposed)throw new ObjectDisposedException(nameof(LocalOutbox)); }
        void Ensure() { EnsureAlive();Guard.Require(!blocked,"durability-stopped","restore committed disk state before issuing more commands"); }
        public void Dispose() { disposed=true; } // The caller still owns and disposes the shared store.
    }
}
