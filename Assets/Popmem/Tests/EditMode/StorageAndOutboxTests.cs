using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Tests
{
    [TestFixture]
    public sealed class StorageAndOutboxTests : StoreFixture
    {
        [Test,Category("SharedRequired"),Property("Requirement","R-STO-01"),Property("Oracle","Guide section 9; read physical envelope, independently SHA256 its exact UTF8 payload, then read typed content")]
        public void WritesVerifyActualBytesAndRetainPriorVersion()
        {
            Store.Write("qa",new DummyAccepted {payload_id="before",payload_sha256=TestData.SceneHash});
            Store.Write("qa",new DummyAccepted {payload_id="after",payload_sha256=TestData.SceneHash});
            string path=Store.CommittedPathForTesting("qa");var outer=JObject.Parse(File.ReadAllText(path));
            using(var sha=System.Security.Cryptography.SHA256.Create()) {
                string hash=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes((string)outer["payload_json"]))).Replace("-","").ToLowerInvariant();
                Assert.That((string)outer["payload_sha256"],Is.EqualTo(hash));
            }
            Assert.That(Store.Read<DummyAccepted>("qa").payload_id,Is.EqualTo("after"));
            Assert.That(JObject.Parse((string)JObject.Parse(File.ReadAllText(path+".previous"))["payload_json"])["payload_id"].Value<string>(),Is.EqualTo("before"));
        }
        [TestCase(WriteStage.TemporaryWritten),TestCase(WriteStage.Flushed),TestCase(WriteStage.Validated),TestCase(WriteStage.BeforeCommit)]
        [Category("SharedRequired"),Property("Requirement","R-STO-02"),Property("Oracle","Old committed bytes must be identical at every injected pre-replace failure; uncommitted temporary is never loaded")]
        public void InterruptedPreCommitPreservesOriginal(WriteStage stage)
        {
            Store.Write("qa",new DummyAccepted {payload_id="old",payload_sha256=TestData.SceneHash});
            string path=Store.CommittedPathForTesting("qa"),old=File.ReadAllText(path);Store.Dispose();
            Store=new FileStateStore(DirectoryPath,(s,k)=>{if(s==stage)throw new IOException("INJECTED interrupted write");});
            Assert.Throws<IOException>(()=>Store.Write("qa",new DummyAccepted {payload_id="new",payload_sha256=TestData.SceneHash}));
            Assert.That(File.ReadAllText(path),Is.EqualTo(old));Assert.That(Store.Read<DummyAccepted>("qa").payload_id,Is.EqualTo("old"));
            Assert.That(Directory.GetFiles(DirectoryPath,"qa.json.tmp.*").Length,Is.EqualTo(1));
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-STO-02"),Property("Oracle","Post-replace exception is commit-uncertain: fresh read must return new bytes, not stale in-memory retry")]
        public void FailureAfterReplaceReopensCommittedNewValue()
        {
            Store.Write("qa",new DummyAccepted {payload_id="old",payload_sha256=TestData.SceneHash});Store.Dispose();
            Store=new FileStateStore(DirectoryPath,(s,k)=>{if(s==WriteStage.AfterCommit)throw new IOException("INJECTED after replace");});
            Assert.Throws<IOException>(()=>Store.Write("qa",new DummyAccepted {payload_id="new",payload_sha256=TestData.SceneHash}));
            Store.Dispose();Store=new FileStateStore(DirectoryPath);Assert.That(Store.Read<DummyAccepted>("qa").payload_id,Is.EqualTo("new"));
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-FAULT-CHECKPOINT"),Property("Oracle","Change valid inner checkpoint text but retain envelope checksum: constructor must reject, not restore/repair the prior version")]
        public void CorruptCheckpointCannotBeAccepted()
        {
            using(var app=NewApp()) {TestData.ToAssay(app,Clock);app.SaveDraft("original QA draft");}
            string path=Store.CommittedPathForTesting("profile");var outer=JObject.Parse(File.ReadAllText(path));var payload=JObject.Parse((string)outer["payload_json"]);
            payload["checkpoint"]["responses"][0]["draft_text"]="tampered QA draft";outer["payload_json"]=payload.ToString(Newtonsoft.Json.Formatting.None);
            string damaged=outer.ToString();File.WriteAllText(path,damaged);
            TestData.Error("corrupt-record",()=>{using(var ignored=NewApp()) { }});Assert.That(File.ReadAllText(path),Is.EqualTo(damaged));
            Assert.That(File.Exists(path+".previous"),Is.True,"backup existing does not authorize silent rollback");
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-STO-03"),Property("Oracle","A required immutable world is indispensable even when profile JSON/checksum remain intact")]
        public void MissingManifestAndWrongFixtureFailClosed()
        {
            using(var app=NewApp()) {app.NewRun(new LaunchSettings());app.SceneReady();
                TestData.Error("scene-mismatch",()=>StateValidation.Journal(app.Snapshot(),Store,new string('b',64),DummyIdentity.Resolve("QA-001").participant_key));
                File.Delete(Store.CommittedPathForTesting("world_"+app.Current().world.sha256));}
            TestData.Error("missing-record",()=>{using(var ignored=NewApp()) { }});
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-SCHEMA-01"),Property("Oracle","Explicit schema rejection preserves original envelope; no migration exists")]
        public void UnsupportedSchemaPreserved()
        {
            using(var app=NewApp()) {app.NewRun(new LaunchSettings());var altered=app.Snapshot();altered.checkpoint.schema_version=99;Store.Write("profile",altered);}
            string path=Store.CommittedPathForTesting("profile"),before=File.ReadAllText(path);
            TestData.Error("unsupported-schema",()=>{using(var ignored=NewApp()) { }});Assert.That(File.ReadAllText(path),Is.EqualTo(before));
        }
        [TestCase("../profile"),TestCase("/tmp/x"),TestCase("C:\\QA"),TestCase("a/b"),TestCase("a..b"),TestCase("é")]
        [Category("SharedRequired"),Property("Requirement","R-STO-04"),Property("Oracle","Safe key grammar is lowercase ASCII alphanumeric plus underscore/hyphen, max96; text never a path")]
        public void UnsafePathsRejected(string key)
        { TestData.Error("unsafe-path",()=>Store.Write(key,new DummyAccepted())); }
        [Test,Category("AstraAdded"),Property("Requirement","R-STO-04"),Property("Oracle","Exclusive lease prevents duplicate launch writers; synchronous owner-thread policy is explicit")]
        public void SecondWriterAndForeignThreadAreRejected()
        {
            Assert.Throws<IOException>(()=>{using(var other=new FileStateStore(DirectoryPath)) { }});
            Exception failure=null;var thread=new Thread(()=>{try{Store.Exists("qa");}catch(Exception e){failure=e;}});thread.Start();Assert.That(thread.Join(5000),Is.True);
            Assert.That(failure,Is.TypeOf<ContractException>());Assert.That(((ContractException)failure).Code,Is.EqualTo("store-thread"));
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-STO-05"),Property("Oracle","Dispose requested inside the synchronous pending write cancels before replacement and releases its lease")]
        public void DisposalWhileWritePendingDoesNotCommit()
        {
            Store.Write("qa",new DummyAccepted {payload_id="old",payload_sha256=TestData.SceneHash});string path=Store.CommittedPathForTesting("qa"),before=File.ReadAllText(path);
            Store.Dispose();Store=new FileStateStore(DirectoryPath,(s,k)=>{if(s==WriteStage.Flushed)Store.Dispose();});
            Assert.Throws<ObjectDisposedException>(()=>Store.Write("qa",new DummyAccepted {payload_id="new",payload_sha256=TestData.SceneHash}));
            Assert.That(File.ReadAllText(path),Is.EqualTo(before));Store=new FileStateStore(DirectoryPath);Assert.That(Store.Read<DummyAccepted>("qa").payload_id,Is.EqualTo("old"));
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-ASSAY-STORAGE"),Property("Oracle","Write denial does not publish draft or advance prompt; durability stop remains until committed-state restore")]
        public void DraftWriteDenialStopsButKeepsPriorDraft()
        {
            bool deny=false;Store.Dispose();Store=new FileStateStore(DirectoryPath,(s,k)=>{if(deny&&k=="profile"&&s==WriteStage.BeforeCommit)throw new UnauthorizedAccessException("INJECTED write denial");});
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);app.SaveDraft("saved QA");deny=true;
                Assert.Throws<UnauthorizedAccessException>(()=>app.SaveDraft("new unsaved QA"));Assert.That(app.DurabilityStopped,Is.True);
                Assert.That(app.Current().responses[0].draft_text,Is.EqualTo("saved QA"));Assert.That(Store.Read<ProfileJournal>("profile").checkpoint.probe_index,Is.Zero);
                deny=false;app.Restore();Assert.That(app.CurrentResponse().draft_text,Is.EqualTo("saved QA"));
            }
        }
        [TestCase(WriteStage.BeforeCommit, false),TestCase(WriteStage.AfterCommit, true)]
        [Category("AstraAdded"),Property("Requirement","R-COMPLETE-ATOMIC"),Property("Oracle","One profile envelope holds completion, four submissions, fare, session tally and queue; none or all survive commit boundary")]
        public void CompletionFaultHasNoSplitFareQueueOrSession(WriteStage stage,bool committed)
        {
            bool inject=false;Store.Dispose();Store=new FileStateStore(DirectoryPath,(s,k)=>{if(inject&&k=="profile"&&s==stage)throw new IOException("INJECTED completion boundary");});
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);inject=true;Assert.Throws<IOException>(()=>app.Complete());
                inject=false;app.Restore();var disk=Store.Read<ProfileJournal>("profile");Assert.That(disk.participant.earnings.Count,Is.EqualTo(committed?1:0));
                Assert.That(disk.outbox.Count,Is.EqualTo(committed?1:0));Assert.That(disk.participant.completed_study_sessions.Count,Is.EqualTo(committed?1:0));
                if(!committed)Assert.That(app.Complete(),Is.True);else Assert.That(app.Complete(),Is.False);
                Assert.That(Store.Read<ProfileJournal>("profile").participant.earnings.Sum(x=>x.amount_cents),Is.EqualTo(15000));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-OUTBOX-01"),Property("Oracle","Durable acceptance may precede timeout; same ID/hash retry obtains duplicate simulated receipt and persists attempt history")]
        public void TimeoutAfterAcceptRetriesSameKeyAcrossRestart()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);app.Complete();
                app.FlushOne(new DurableDummyTransport(Store) {Failure=DummyFailure.TimeoutAfterAccept});
                var item=Store.Read<ProfileJournal>("profile").outbox.Single();Assert.That(item.state,Is.EqualTo(OutboxStatus.Pending));Assert.That(item.attempts.Single().result,Is.EqualTo("TimeoutException"));
            }
            using(var app=NewApp()) {
                app.Restore();app.FlushOne(new DurableDummyTransport(Store));var item=Store.Read<ProfileJournal>("profile").outbox.Single();
                Assert.That(item.state,Is.EqualTo(OutboxStatus.Acknowledged));Assert.That(item.receipt.status,Is.EqualTo("duplicate"));Assert.That(item.receipt.simulated,Is.True);
                Assert.That(item.attempts.Count,Is.EqualTo(2));Assert.That(item.payload_sha256,Is.EqualTo(item.receipt.payload_sha256));
                app.FlushOne(new DurableDummyTransport(Store));Assert.That(app.Snapshot().outbox.Single().attempts.Count,Is.EqualTo(2));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-FAULT-ACK"),Property("Oracle","Even a simulated accepted acknowledgement for the correct ID cannot acknowledge a different content hash")]
        public void MismatchedAcknowledgementRemainsPending()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);app.Complete();
                app.FlushOne(new DurableDummyTransport(Store) {Failure=DummyFailure.CorruptHash});
                var item=Store.Read<ProfileJournal>("profile").outbox.Single();Assert.That(item.state,Is.EqualTo(OutboxStatus.Pending));Assert.That(item.receipt,Is.Null);
                Assert.That(item.attempts.Single().result,Is.EqualTo("ack-mismatch"));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-OUTBOX-02"),Property("Oracle","Capacity is64 pending records, not total receipt history; no silent oldest-item eviction")]
        public void FullOutboxRejectsAndAcknowledgedItemsDoNotConsumePendingCapacity()
        {
            var items=Enumerable.Range(0,64).Select(i=>new OutboxItem {payload_id="qa-"+i}).ToList();
            TestData.Error("outbox-full",()=>OutboxRules.RequireRoom(items));Assert.That(items.Count,Is.EqualTo(64));
            items[0].state=OutboxStatus.Acknowledged;Assert.DoesNotThrow(()=>OutboxRules.RequireRoom(items));Assert.That(items.Count,Is.EqualTo(64));
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-OUTBOX-03"),Property("Oracle","Same sink id with different valid body/hash is conflict; a receipt cannot imply a live server")]
        public void DummySinkRejectsChangedPayloadAndUnsimulatedReceipt()
        {
            var sink=new DurableDummyTransport(Store);string body="{\"dummy_qa\":true}",hash=JsonRecords.HashText(body);
            var receipt=sink.Send("qa-payload",hash,body);Assert.That(receipt.simulated,Is.True);
            string changed="{\"dummy_qa\":false}";TestData.Error("idempotency-conflict",()=>sink.Send("qa-payload",JsonRecords.HashText(changed),changed));
            receipt.simulated=false;TestData.Error("not-simulated",()=>OutboxRules.CheckReceipt(new OutboxItem {payload_id="qa-payload",payload_sha256=hash},receipt));
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-TELEM-01"),Property("Oracle","A failed synchronous flush retains25 rows; retry commits same rows; no fabricated success or silent buffer discard")]
        public void TelemetryBackpressureRetainsAndReportsMissedSamples()
        {
            var buffer=new TelemetryBuffer();var saved=new List<TelemetryChunk>();bool deny=true;
            Action<TelemetryChunk> commit=c=>{if(deny)throw new IOException("INJECTED full disk");saved.Add(c);};
            for(int i=0;i<24;i++)buffer.Sample(i*.25,skipped=>new TelemetryRow {sequence=i,skipped_samples=skipped},commit);
            Assert.Throws<IOException>(()=>buffer.Sample(6,skipped=>new TelemetryRow {sequence=24,skipped_samples=skipped},commit));
            deny=false;buffer.Flush(commit);Assert.That(saved.Single().rows.Length,Is.EqualTo(25));Assert.That(saved.Single().rows[24].skipped_samples,Is.GreaterThanOrEqualTo(0));
            buffer.Flush(commit);Assert.That(saved.Count,Is.EqualTo(1));
            buffer.Sample(9,skipped=>new TelemetryRow {skipped_samples=skipped},commit);buffer.Flush(commit);Assert.That(saved.Last().rows.Single().skipped_samples,Is.GreaterThan(0));
        }
    }
    [TestFixture]
    public sealed class SerializationTests
    {
        [Serializable] public sealed class Numbers { public double z;public string a="";public double[] values=Array.Empty<double>(); }
        [Test,Category("SharedRequired"),Property("Requirement","R-HASH-01"),Property("Oracle","Hand vector: ordinal keys a,values,z; ASCII escaped é; invariantG17 .1; negativezero normalized0; no whitespace")]
        public void CanonicalHandVectorAndCultureInvariant()
        {
            var old=System.Globalization.CultureInfo.CurrentCulture;
            try { System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo("fr-FR");
                Assert.That(JsonRecords.Write(new Numbers {a="é",z=-0.0,values=new[]{.1,1.0}}),Is.EqualTo("{\"a\":\"\\u00e9\",\"values\":[0.10000000000000001,1],\"z\":0}"));
            }finally{System.Globalization.CultureInfo.CurrentCulture=old;}
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-SCHEMA-01"),Property("Oracle","No constructor defaults may mask missingfields; duplicate/unknown fields and nonfinite values rejected before semantic use")]
        public void RejectMissingUnknownDuplicateAndNonfinite()
        {
            TestData.Error("missing-field",()=>JsonRecords.Read<Numbers>("{\"a\":\"x\",\"values\":[]}"));
            TestData.Error("invalid-json",()=>JsonRecords.Read<Numbers>("{\"a\":\"x\",\"values\":[],\"z\":0,\"unknown\":1}"));
            TestData.Error("invalid-json",()=>JsonRecords.Read<Numbers>("{\"a\":\"x\",\"values\":[],\"z\":0,\"z\":1}"));
            Assert.Throws<ContractException>(()=>JsonRecords.Write(new Numbers {z=double.NaN}));
            TestData.Error("record-shape",()=>JsonRecords.Read<Numbers>("{\"a\":\"x\",\"values\":{},\"z\":0}"));
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-HASH-01"),Property("Oracle","Execution run IDs and mode overlays are outside scientific base content; timestamps never seed or hash that base")]
        public void ExecutionsShareContentButNotEnvelopeIdentity()
        {
            var content=TestData.Content();var a=new DriveManifest {run_id="run-a",content=content,content_id=JsonRecords.Hash(content),overlay=Planner.Overlay(content,RunMode.Normal)};
            var b=new DriveManifest {run_id="run-b",content=content,content_id=JsonRecords.Hash(content),overlay=Planner.Overlay(content,RunMode.Challenge)};
            Assert.That(a.content_id,Is.EqualTo(b.content_id));Assert.That(JsonRecords.Hash(a),Is.Not.EqualTo(JsonRecords.Hash(b)));
        }
    }
}
