using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;
using Popmem.Runtime.Outbox;

namespace Popmem.Tests.Modules
{
    // Deliberately self-contained: this suite compiles with Core, Storage and Outbox only.
    [TestFixture]
    public sealed class ModularOutboxTests
    {
        sealed class Clock : IClock
        {
            public double MonotonicSeconds { get { return 0; } }
            public DateTimeOffset UtcNow { get { return new DateTimeOffset(2026,11,11,12,0,0,TimeSpan.Zero); } }
        }
        sealed class Transport : IDataTransport
        {
            public Func<string,string,string,TransportReceipt> SendAction;
            public int Sends;
            public TransportReceipt Send(string id,string hash,string body)
            { Sends++;return SendAction==null?Receipt(id,hash):SendAction(id,hash,body); }
        }
        sealed class ProductionValidator : IReceiptValidator
        {
            public bool Simulated { get { return false; } }
            public void Validate(OutboxItem item,TransportReceipt receipt)
            { Guard.Require(receipt.receipt_id=="verified-server-receipt","receipt-id","test validation failed"); }
        }
        sealed class MutatingValidator : IReceiptValidator
        {
            public bool Simulated { get { return true; } }
            public void Validate(OutboxItem item,TransportReceipt receipt)
            { item.payload_id="changed-item";receipt.payload_id="changed-receipt"; }
        }
        FileStateStore store;string directory;
        readonly Clock clock=new Clock();
        [SetUp] public void SetUp()
        {
            var parent=Directory.Exists("/private/tmp")?"/private/tmp":Path.GetTempPath();
            directory=Path.Combine(parent,"popmem-outbox-test-"+Guid.NewGuid().ToString("N"));store=new FileStateStore(directory);
        }
        [TearDown] public void TearDown()
        { store?.Dispose();if(directory!=null&&Directory.Exists(directory))Directory.Delete(directory,true); }
        static TransportReceipt Receipt(string id,string hash)
        { return new TransportReceipt { payload_id=id,payload_sha256=hash,receipt_id=SeedDerivation.Hash(id,hash,"dummy-receipt-v1"),status="accepted",simulated=true }; }
        static void Error(string code,TestDelegate action)
        { Assert.That(Assert.Throws<ContractException>(action).Code,Is.EqualTo(code)); }

        [Test,Category("AstraAdded"),Property("Requirement","F10-Retention"),Property("Oracle","Acknowledged history has an explicit retained bound; enqueue must stop before creating a journal that restore will reject")]
        public void RetainedHistoryStopsBeforeUnrestorableQueue()
        {
            var items=Enumerable.Range(0,OutboxRules.MaximumRetainedItems).Select(i=>new OutboxItem { payload_id="result-"+i,state=OutboxStatus.Acknowledged }).ToList();
            Error("outbox-limit",()=>OutboxRules.RequireRoom(items));
            Assert.That(items.Count,Is.EqualTo(1024));items.RemoveAt(0);
            Assert.DoesNotThrow(()=>OutboxRules.RequireRoom(items));
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-MODULE"),Property("Oracle","Without any session/planner, canonicalized same-ID payload is queued once and acknowledged after restart")]
        public void StandaloneQueueCanonicalizesDeduplicatesAndRestores()
        {
            using(var queue=new LocalOutbox(store,clock)) {
                Assert.That(queue.EnqueueJson("result-1","{\"z\":1,\"a\":\"水\"}"),Is.True);
                Assert.That(queue.EnqueueJson("result-1","{\"a\":\"水\", \"z\":1}"),Is.False);
                Error("idempotency-conflict",()=>queue.EnqueueJson("result-1","{\"z\":2}"));
                var snapshot=queue.Snapshot();snapshot.items.Clear();Assert.That(queue.Snapshot().items.Count,Is.EqualTo(1));
            }
            using(var queue=new LocalOutbox(store,clock)) {
                var sink=new Transport();Assert.That(queue.FlushOne(sink),Is.True);
                Assert.That(queue.Snapshot().items.Single().state,Is.EqualTo(OutboxStatus.Acknowledged));
                Assert.That(queue.FlushOne(sink),Is.False);Assert.That(sink.Sends,Is.EqualTo(1));
                Assert.That(queue.EnqueueJson("result-1","{\"z\":1,\"a\":\"水\"}"),Is.False);
            }
            using(var queue=new LocalOutbox(store,clock))Assert.That(queue.Snapshot().items.Single().state,Is.EqualTo(OutboxStatus.Acknowledged));
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-DURABILITY"),Property("Oracle","Transport inspects committed Sending intent; timeout retains stable ID/hash and retry is a second durable attempt")]
        public void AttemptIsDurableBeforeSendAndTimeoutRetriesSamePayload()
        {
            string originalHash=null;bool accepted=false;
            var transport=new Transport { SendAction=(id,hash,body)=> {
                var disk=store.Read<LocalOutboxJournal>("local_outbox");
                Assert.That(disk.items.Single().state,Is.EqualTo(OutboxStatus.Sending));
                Assert.That(disk.items.Single().attempts.Last().completed_utc,Is.Empty);
                Assert.That(hash,Is.EqualTo(JsonRecords.HashText(body)));
                if(!accepted) { accepted=true;originalHash=hash;throw new TimeoutException(); }
                Assert.That(hash,Is.EqualTo(originalHash));var receipt=Receipt(id,hash);receipt.status="duplicate";return receipt;
            } };
            using(var queue=new LocalOutbox(store,clock)) { queue.EnqueueJson("result-1","[1,2,3]");Assert.That(queue.FlushOne(transport),Is.False); }
            using(var queue=new LocalOutbox(store,clock)) {
                Assert.That(queue.FlushOne(transport),Is.True);var item=queue.Snapshot().items.Single();
                Assert.That(item.attempts.Select(x=>x.result),Is.EqualTo(new[]{"TimeoutException","acknowledged-simulated"}));
                Assert.That(item.receipt.status,Is.EqualTo("duplicate"));
            }
        }
        [TestCase(WriteStage.BeforeCommit,false),TestCase(WriteStage.AfterCommit,true)]
        [Category("AstraAdded"),Property("Requirement","F10-DURABILITY"),Property("Oracle","Enqueue failure publishes no unconfirmed memory; restore reads actual commit and retry never duplicates queue intent")]
        public void EnqueueCommitUncertaintyRequiresRestore(WriteStage stage,bool committed)
        {
            bool fail=false;store.Dispose();store=new FileStateStore(directory,(s,k)=>{if(fail&&k=="local_outbox"&&s==stage)throw new IOException("injected");});
            using(var queue=new LocalOutbox(store,clock)) {
                fail=true;Assert.Throws<IOException>(()=>queue.EnqueueJson("result-1","{}"));
                Assert.That(queue.DurabilityStopped,Is.True);Assert.That(queue.Snapshot().items,Is.Empty);
                Error("durability-stopped",()=>queue.EnqueueJson("result-2","{}"));
                fail=false;queue.Restore();Assert.That(queue.Snapshot().items.Count,Is.EqualTo(committed?1:0));
                Assert.That(queue.EnqueueJson("result-1","{}"),Is.EqualTo(!committed));Assert.That(queue.Snapshot().items.Count,Is.EqualTo(1));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-DURABILITY"),Property("Oracle","Failed intent commit performs zero transport calls; later restore permits one send")]
        public void FailedAttemptCommitNeverCallsTransport()
        {
            bool fail=false;store.Dispose();store=new FileStateStore(directory,(s,k)=>{if(fail&&k=="local_outbox"&&s==WriteStage.BeforeCommit)throw new IOException("injected");});
            using(var queue=new LocalOutbox(store,clock)) {
                queue.EnqueueJson("result-1","{}");var transport=new Transport();fail=true;
                Assert.Throws<IOException>(()=>queue.FlushOne(transport));Assert.That(transport.Sends,Is.Zero);
                fail=false;queue.Restore();Assert.That(queue.FlushOne(transport),Is.True);Assert.That(transport.Sends,Is.EqualTo(1));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-DURABILITY"),Property("Oracle","Failed receipt commit retains Sending; restored retry records unresolved attempt and does not invent a receipt")]
        public void FailedReceiptCommitRetriesUncertainAcceptance()
        {
            bool fail=false;int writes=0;store.Dispose();store=new FileStateStore(directory,(s,k)=>{
                if(fail&&k=="local_outbox"&&s==WriteStage.BeforeCommit&&++writes==2)throw new IOException("injected receipt write");
            });
            using(var queue=new LocalOutbox(store,clock)) {
                queue.EnqueueJson("result-1","{}");var transport=new Transport();fail=true;
                Assert.Throws<IOException>(()=>queue.FlushOne(transport));Assert.That(transport.Sends,Is.EqualTo(1));
                fail=false;queue.Restore();Assert.That(queue.Snapshot().items.Single().state,Is.EqualTo(OutboxStatus.Sending));
                Assert.That(queue.FlushOne(transport),Is.True);
                Assert.That(queue.Snapshot().items.Single().attempts.First().result,Is.EqualTo("interrupted-unknown-outcome"));
                Assert.That(transport.Sends,Is.EqualTo(2));
            }
        }
        [TestCase("hash"),TestCase("status"),TestCase("simulated"),TestCase("identity")]
        [Category("AstraAdded"),Property("Requirement","F10-RECEIPT"),Property("Oracle","Wrong hash, acceptance status, simulated flag or receipt ID cannot acknowledge a payload")]
        public void InvalidReceiptRemainsPending(string fault)
        {
            using(var queue=new LocalOutbox(store,clock)) {
                queue.EnqueueJson("result-1","{}");
                var transport=new Transport { SendAction=(id,hash,body)=> {
                    var receipt=Receipt(id,hash);if(fault=="hash")receipt.payload_sha256=new string('0',64);
                    if(fault=="status")receipt.status="queued";if(fault=="simulated")receipt.simulated=false;
                    if(fault=="identity")receipt.receipt_id="other";return receipt;
                } };
                Assert.That(queue.FlushOne(transport),Is.False);var item=queue.Snapshot().items.Single();
                Assert.That(item.state,Is.EqualTo(OutboxStatus.Pending));Assert.That(item.receipt,Is.Null);
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-CAPACITY"),Property("Oracle","64 pending payloads are retained; the 65th is rejected; same-ID retry remains idempotent at capacity")]
        public void CapacityDoesNotEvictAndDoesNotRejectIdenticalRetry()
        {
            using(var queue=new LocalOutbox(store,clock)) {
                for(int i=0;i<64;i++)queue.EnqueueJson("result-"+i,"{}");
                Error("outbox-full",()=>queue.EnqueueJson("result-65","{}"));
                Assert.That(queue.EnqueueJson("result-0","{}"),Is.False);Assert.That(queue.Snapshot().items.Count,Is.EqualTo(64));
                Assert.That(queue.FlushOne(new Transport()),Is.True);Assert.That(queue.EnqueueJson("result-65","{}"),Is.True);
            }
        }
        [TestCase("{\"a\":1,\"a\":2}"),TestCase("{} {}"),TestCase("null"),TestCase("\"string\"")]
        [Category("AstraAdded"),Property("Requirement","F10-JSON"),Property("Oracle","Duplicate keys, extra roots and non-record root values are rejected before writing queue intent")]
        public void MalformedPayloadDoesNotCreateIntent(string json)
        {
            using(var queue=new LocalOutbox(store,clock)) {
                Assert.Throws<ContractException>(()=>queue.EnqueueJson("result-1",json));Assert.That(queue.Snapshot().items,Is.Empty);
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-RECEIPT"),Property("Oracle","Explicit production validator is necessary and cannot bypass the common payload hash check")]
        public void ProductionValidatorStillMustMatchPayloadIdentity()
        {
            using(var queue=new LocalOutbox(store,clock,"production_test",new ProductionValidator())) {
                queue.EnqueueJson("result-1","{}");
                var transport=new Transport { SendAction=(id,hash,body)=>new TransportReceipt {
                    payload_id=id,payload_sha256=new string('0',64),receipt_id="verified-server-receipt",status="accepted",simulated=false } };
                Assert.That(queue.FlushOne(transport),Is.False);
                transport.SendAction=(id,hash,body)=>new TransportReceipt {
                    payload_id=id,payload_sha256=hash,receipt_id="verified-server-receipt",status="accepted",simulated=false };
                Assert.That(queue.FlushOne(transport),Is.True);
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-RECEIPT"),Property("Oracle","Validator arguments are defensive copies and cannot rewrite the committed queue or receipt identity")]
        public void ValidatorCannotRewriteQueueOrReceiptIdentity()
        {
            using(var queue=new LocalOutbox(store,clock,"validator_test",new MutatingValidator())) {
                queue.EnqueueJson("result-1","{}");Assert.That(queue.FlushOne(new Transport()),Is.True);
                var item=queue.Snapshot().items.Single();Assert.That(item.payload_id,Is.EqualTo("result-1"));
                Assert.That(item.receipt.payload_id,Is.EqualTo("result-1"));queue.Restore();
                Assert.That(queue.Snapshot().items.Single().payload_id,Is.EqualTo("result-1"));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-REENTRANCY"),Property("Oracle","Transport callback cannot mutate, restore or recursively send the same queue")]
        public void ReentrantTransportCannotChangeJournal()
        {
            using(var queue=new LocalOutbox(store,clock)) {
                queue.EnqueueJson("result-1","{}");
                var transport=new Transport();transport.SendAction=(id,hash,body)=> {
                    Error("outbox-reentrancy",()=>queue.EnqueueJson("nested","{}"));
                    Error("outbox-reentrancy",()=>queue.Restore());
                    Error("outbox-reentrancy",()=>queue.FlushOne(transport));
                    return Receipt(id,hash);
                };
                Assert.That(queue.FlushOne(transport),Is.True);Assert.That(queue.Snapshot().items.Count,Is.EqualTo(1));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F10-RESTORE"),Property("Oracle","Missing immutable payload prevents queue restore rather than silently dropping the queued item")]
        public void MissingPayloadFailsRestore()
        {
            using(var queue=new LocalOutbox(store,clock)) {
                queue.EnqueueJson("result-1","{}");var reference=queue.Snapshot().items.Single().payload;
                File.Delete(store.CommittedPathForTesting("outbox_payload_"+reference.sha256));
                Error("missing-record",()=>queue.Restore());
                Assert.That(queue.DurabilityStopped,Is.True);
                Error("durability-stopped",()=>queue.EnqueueJson("result-2","{}"));
                Error("durability-stopped",()=>queue.FlushOne(new Transport()));
            }
        }
    }
}
