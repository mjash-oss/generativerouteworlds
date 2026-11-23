using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;
using Popmem.Runtime.Assay;

namespace Popmem.Tests
{
    [TestFixture] public sealed class ModularAssayTests
    {
        string directory;
        FileStateStore store;
        AssayClock clock;
        [SetUp] public void SetUp()
        {
            directory=Path.Combine(Directory.Exists("/private/tmp")?"/private/tmp":Path.GetTempPath(),"popmem-assay-test-"+Guid.NewGuid().ToString("N"));
            store=new FileStateStore(directory);clock=new AssayClock();
        }
        [TearDown] public void TearDown() { store?.Dispose();if(Directory.Exists(directory))Directory.Delete(directory,true); }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Four literal guide prompts must be durable before first display; no planner/profile/world/scene is created")]
        public void StandaloneSessionPersistsExactProbeWithoutExperiment()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                Assert.That(assay.Probe().prompts,Is.EqualTo(new[] { "Summarize the route.","Describe the different zones you remember along the route.","Describe key moments you remember from your drives.","Describe turn-by-turn directions to help a relief driver fill in for you." }));
                var disk=store.Read<AssayState>(assay.StateKey);
                Assert.That(disk.responses.Count,Is.EqualTo(4));Assert.That(disk.responses[0].displayed,Is.True);Assert.That(disk.responses.Skip(1).All(r=>!r.displayed),Is.True);
                Assert.That(store.Exists("profile"),Is.False);Assert.That(disk.probe.sha256,Is.EqualTo(JsonRecords.Hash(assay.Probe())));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Unicode/newline text persists exactly; input2 and submit5 seconds are independently expected")]
        public void ExactTextAndMonotonicTimingArePreserved()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                string text="Café 水 \"route\"\n🚗 second line";
                clock.Now=2;assay.SaveDraft(text);clock.Now=5;assay.SubmitResponse(text,false);
                var r=assay.Snapshot().responses[0];Assert.That(r.final_text,Is.EqualTo(text));Assert.That(r.first_input_elapsed_s,Is.EqualTo(2));Assert.That(r.submitted_elapsed_s,Is.EqualTo(5));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Stable response-ID retry cannot consume next prompt; a blank requires a separate confirmed action")]
        public void BlankConfirmationAndStableRetryPreserveOrder()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                string id=assay.CurrentResponse().response_id;
                Error("blank-confirmation",()=>assay.SubmitResponse(" \n",false));Assert.That(assay.PromptIndex,Is.Zero);
                Assert.That(assay.RetrySubmission(id," \n",true),Is.True);Assert.That(assay.RetrySubmission(id," \n",true),Is.False);Assert.That(assay.PromptIndex,Is.EqualTo(1));
                Error("submission-conflict",()=>assay.RetrySubmission(id,"different",false));
                Error("response-order",()=>assay.RetrySubmission(assay.Snapshot().responses[3].response_id,"future",false));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Missing fourth submission remains incomplete; fourth durable submission completes exactly once")]
        public void CompletionRequiresAllFourSeparateSubmissions()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                for(int i=0;i<3;i++)assay.SubmitResponse("response "+i,false);
                Assert.That(assay.IsComplete,Is.False);var last=assay.CurrentResponse().response_id;
                Assert.That(assay.RetrySubmission(last,"last",false),Is.True);Assert.That(assay.IsComplete,Is.True);Assert.That(assay.RetrySubmission(last,"last",false),Is.False);
                Assert.That(store.Read<AssayState>(assay.StateKey).responses.All(r=>r.submitted),Is.True);
                Error("response-phase",()=>assay.CurrentResponse());Error("response-phase",()=>assay.SaveDraft("extra"));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Restart at clock10000 resumes saved2 seconds, then submits at5; first onset and draft remain unchanged")]
        public void RestartExcludesDowntimeAndPreservesDraftAndFirstOnset()
        {
            string segment;
            using(var assay=new AssaySession(store,clock,"golden-run-01")) { clock.Now=2;assay.SaveDraft("preserved");segment=assay.Snapshot().segment_id; }
            clock.Now=10000;
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                Assert.That(assay.Elapsed,Is.EqualTo(2));Assert.That(assay.CurrentResponse().draft_text,Is.EqualTo("preserved"));Assert.That(assay.Snapshot().segment_id,Is.Not.EqualTo(segment));
                clock.Now+=3;assay.SubmitResponse("preserved",false);var r=assay.Snapshot().responses[0];
                Assert.That(r.onset_elapsed_s,Is.Zero);Assert.That(r.onset_segment,Is.EqualTo(segment));Assert.That(r.submitted_elapsed_s,Is.EqualTo(5));
            }
        }
        [TestCase(WriteStage.BeforeCommit,false),TestCase(WriteStage.AfterCommit,true),Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Before-replace failure preserves first prompt; after-replace uncertain failure restores second; stale writes blocked")]
        public void WriteFailuresRequireDiskRestoreWithoutDuplicateSubmission(WriteStage stage,bool committed)
        {
            store.Dispose();bool inject=false;
            store=new FileStateStore(directory,(at,key)=>{if(inject&&at==stage&&key.StartsWith("assay_",StringComparison.Ordinal))throw new IOException("injected");});
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                string id=assay.CurrentResponse().response_id;inject=true;
                Assert.Throws<IOException>(()=>assay.RetrySubmission(id,"one",false));Assert.That(assay.DurabilityStopped,Is.True);
                Error("durability-stopped",()=>assay.SaveDraft("stale"));inject=false;assay.Restore();
                Assert.That(assay.PromptIndex,Is.EqualTo(committed?1:0));Assert.That(assay.RetrySubmission(id,"one",false),Is.EqualTo(!committed));Assert.That(assay.PromptIndex,Is.EqualTo(1));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Returned snapshots cannot mutate drafts, wording, or submission index")]
        public void PublicSnapshotsAreDefensiveCopies()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                assay.CurrentResponse().draft_text="outside";assay.Snapshot().prompt_index=4;assay.Probe().prompts[0]="altered";
                Assert.That(assay.CurrentResponse().draft_text,Is.Empty);Assert.That(assay.PromptIndex,Is.Zero);Assert.That(assay.Probe().prompts[0],Is.EqualTo("Summarize the route."));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Corrupt saved prompt order is rejected rather than skipping required responses")]
        public void RestoreRejectsCorruptOrderingAndCrossRunReuse()
        {
            string key;
            using(var assay=new AssaySession(store,clock,"golden-run-01")) { key=assay.StateKey; }
            Error("assay-run-mismatch",()=>new AssaySession(store,clock,"another-run",key));
            var corrupt=store.Read<AssayState>(key);corrupt.prompt_index=3;store.Write(key,corrupt);
            Error("response-order",()=>new AssaySession(store,clock,"golden-run-01"));
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Overlength input is explicitly rejected without truncating previously committed draft")]
        public void OverlengthDraftIsRejectedWithoutTruncation()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                assay.SaveDraft("safe");Error("response-length",()=>assay.SaveDraft(new string('x',20001)));Assert.That(assay.CurrentResponse().draft_text,Is.EqualTo("safe"));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","Clock regression rejects submission without advancing prompt or losing draft")]
        public void RegressingClockCannotAdvanceAssay()
        {
            clock.Now=100;
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                clock.Now=99;Assert.Throws<ContractException>(()=>assay.SubmitResponse("answer",false));clock.Now=100;Assert.That(assay.PromptIndex,Is.Zero);
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","F11-ModularAssay"),Property("Oracle","A restore failing before disk write must keep the previous in-memory session blocked")]
        public void RestoreValidationFailureCannotReleaseDurabilityStop()
        {
            using(var assay=new AssaySession(store,clock,"golden-run-01")) {
                var corrupt=store.Read<AssayState>(assay.StateKey);corrupt.revision=long.MaxValue;store.Write(assay.StateKey,corrupt);
                Assert.Throws<OverflowException>(()=>assay.Restore());Assert.That(assay.DurabilityStopped,Is.True);
                Error("durability-stopped",()=>assay.SaveDraft("stale"));
            }
        }
        static void Error(string code,TestDelegate action) { Assert.That(Assert.Throws<ContractException>(action).Code,Is.EqualTo(code)); }
        sealed class AssayClock : IClock
        {
            public double Now;
            public double MonotonicSeconds { get { return Now; } }
            public DateTimeOffset UtcNow { get { return new DateTimeOffset(2026,11,11,12,0,0,TimeSpan.Zero).AddSeconds(Now); } }
        }
    }
}
