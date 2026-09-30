using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Tests
{
    [TestFixture] public sealed class ApplicationAndAssayTests : StoreFixture
    {
        [Test,Category("SharedRequired"),Property("Requirement","G08-Assay"),Property("Oracle","Exact four prompts copied before implementation from guide p9; frozen golden/assay-1-v1.json")]
        public void ExactFourPromptManifestIsDurableBeforeDisplay()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);var c=app.Current();var probe=ImmutableRecords.Get<ProbeManifest>(Store,c.probe,"probe");
                var golden=JObject.Parse(File.ReadAllText(Path.Combine(TestData.Repo,"golden","assay-1-v1.json")));
                Assert.That(probe.prompts,Is.EqualTo(golden["prompts"].Values<string>().ToArray()));Assert.That(c.responses.Count,Is.EqualTo(4));Assert.That(c.responses[0].displayed,Is.True);Assert.That(c.responses.Skip(1).All(x=>!x.displayed),Is.True);
                Assert.That(Store.Read<ProfileJournal>("profile").checkpoint.probe.sha256,Is.EqualTo(JsonRecords.Hash(probe)));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G08-Assay"),Property("Oracle","Literal Unicode/quotes/newlines roundtrip; hand times onset15s,input17s,submit20s on deterministic 120x.125s traversal")]
        public void UnicodeQuotesNewlinesAndResponseTiming()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);string text="Café 水 \"quoted\"\nSecond line\nemoji 🚗";
                Clock.Advance(2);app.SaveDraft(text);Clock.Advance(3);app.SubmitResponse(text,false);
                var r=Store.Read<ProfileJournal>("profile").checkpoint.responses[0];Assert.That(r.final_text,Is.EqualTo(text));Assert.That(r.draft_text,Is.EqualTo(text));Assert.That(r.capture_type,Is.EqualTo("text"));
                Assert.That(r.onset_elapsed_s,Is.EqualTo(15));Assert.That(r.first_input_elapsed_s,Is.EqualTo(17));Assert.That(r.submitted_elapsed_s,Is.EqualTo(20));
                Assert.That(app.Current().audit.All(x=>!x.reason.Contains("Café")),Is.True,"response text belongs in response records, not telemetry");
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G08-Assay"),Property("Oracle","Whitespace requires explicit confirmation; retry same stable response ID cannot become next prompt's submission")]
        public void ConfirmedBlankAndDuplicateSubmit()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);var id=app.CurrentResponse().response_id;
                TestData.Error("blank-confirmation",()=>app.SubmitResponse(" \n",false));Assert.That(app.Current().probe_index,Is.EqualTo(0));
                Assert.That(app.RetrySubmission(id," \n",true),Is.True);Assert.That(app.RetrySubmission(id," \n",true),Is.False);Assert.That(app.Current().probe_index,Is.EqualTo(1));
                TestData.Error("submission-conflict",()=>app.RetrySubmission(id,"different",true));Assert.That(app.Current().responses[0].blank_confirmed,Is.True);
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G08-Assay"),Property("Oracle","Completion must reject a missing fourth submission, even when the response list already has four entries; required missing-response fault oracle")]
        public void MissingFourthSubmissionPreventsCompletion()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);for(int i=0;i<3;i++)app.SubmitResponse("DUMMY QA",false);
                TestData.Error("missing-response",()=>app.Complete());var disk=Store.Read<ProfileJournal>("profile");
                Assert.That(disk.participant.earnings,Is.Empty);Assert.That(disk.outbox,Is.Empty);Assert.That(disk.checkpoint.phase,Is.EqualTo(AppPhase.Assay));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G09-Restore"),Property("Oracle","New monotonic origin must add elapsed intervals, not downtime; draft and scientific parent hashes survive")]
        public void InterruptedAssayRestoresDraftWithNewSegmentAndClockOrigin()
        {
            string oldSegment,hash;
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);Clock.Advance(2);app.SaveDraft("DUMMY preserved\n水");oldSegment=app.Current().segment_id;hash=app.Current().drive.sha256;
            }
            Clock.Now=10000;
            using(var app=NewApp()) {
                app.Restore();Assert.That(app.Current().segment_id,Is.Not.EqualTo(oldSegment));Assert.That(app.Current().segment_number,Is.EqualTo(2));Assert.That(app.Current().drive.sha256,Is.EqualTo(hash));Assert.That(app.CurrentResponse().draft_text,Is.EqualTo("DUMMY preserved\n水"));
                Assert.That(app.Elapsed,Is.EqualTo(17));Clock.Advance(3);app.SubmitResponse("DUMMY preserved\n水",false);Assert.That(app.Current().responses[0].submitted_elapsed_s,Is.EqualTo(20));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G08-Completion"),Property("Oracle","One successful study session, one earnings row, one result outbox item; repeated completion gives no second award")]
        public void CompletionIsOneDurableAggregateTransaction()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);Assert.That(app.Complete(),Is.True);Assert.That(app.Complete(),Is.False);
                var disk=Store.Read<ProfileJournal>("profile");StateValidation.Journal(disk,Store,TestData.SceneHash,disk.participant.participant_key);
                Assert.That(disk.participant.earnings.Count,Is.EqualTo(1));Assert.That(disk.participant.earnings[0].amount_cents,Is.EqualTo(15000));Assert.That(disk.participant.completed_study_sessions.Count,Is.EqualTo(1));Assert.That(disk.outbox.Count,Is.EqualTo(1));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G08-Completion"),Property("Oracle","Required duplicate-fare fault oracle on public completion reducer: second apply cannot mutate earnings or history")]
        public void CompletionReducerRejectsDuplicateFare()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);var p=app.Snapshot().participant;var c=app.Current();var drive=app.PlannedDrive();
                Assert.That(Completion.Apply(p,c,drive),Is.True);string before=JsonRecords.Hash(p);Assert.That(Completion.Apply(p,c,drive),Is.False);Assert.That(p.earnings.Count,Is.EqualTo(1));Assert.That(JsonRecords.Hash(p),Is.EqualTo(before));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","G04-Yoking"),Property("Oracle","Explicit QA rerun uses a new execution ID but same frozen scientific content and no extra study credit")]
        public void ExplicitRerunIsNotASecondStudySession()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);app.Complete();string oldId=app.Current().run_id,content=app.PlannedDrive().content_id;
                TestData.Error("completed-session",()=>app.NewRun(new LaunchSettings()));
                app.NewRun(new LaunchSettings {qa_rerun_reason="QA reproducibility test"});Assert.That(app.Current().run_id,Is.Not.EqualTo(oldId));Assert.That(app.PlannedDrive().content_id,Is.EqualTo(content));
                app.SceneReady();app.BeginDriving();TestData.Traverse(app,Clock);app.FinishDrive();app.BeginAssay();TestData.SubmitFour(app,Clock);app.Complete();
                Assert.That(app.Snapshot().participant.earnings.Count,Is.EqualTo(1));Assert.That(app.Snapshot().participant.history.Count,Is.EqualTo(2));Assert.That(app.Snapshot().participant.completed_run_ids.Count,Is.EqualTo(2));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G05-Recovery"),Property("Oracle","Off-route actual pose/time continue while planned progress is held; rescue is not chargeable requested GPS")]
        public void RecoveryFreezesOnlyPlannedProgressAndSuppressesCalls()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());app.SceneReady();app.BeginDriving();TestData.Traverse(app,Clock,39);var before=app.Current();
                Clock.Advance(.125);app.Tick(new VehicleSample {pose=new PoseRecord(-5,0,40),speed_mps=5},.125);var c=app.Current();
                Assert.That(c.phase,Is.EqualTo(AppPhase.Recovery));Assert.That(c.planned_s_m,Is.EqualTo(39));Assert.That(c.actual_pose.x_m,Is.EqualTo(-5));Assert.That(c.clock.simulation_s,Is.GreaterThan(before.clock.simulation_s));
                Assert.That(c.calls.Count(x=>x.status==CallStatus.Started),Is.EqualTo(before.calls.Count(x=>x.status==CallStatus.Started)));
                app.ConfirmRescue(new VehicleSample {pose=app.SafePose()});Assert.That(app.Phase,Is.EqualTo(AppPhase.Driving));Assert.That(app.Current().incidents.Last().category,Is.EqualTo("mandatory-rescue"));
                app.RequestGps();Assert.That(app.Current().incidents.Last().category,Is.EqualTo("user-gps"));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","G08-Lifecycle"),Property("Oracle","Pause holds simulation time, wall-corresponding monotonic elapsed continues; invalid phase jump cannot bypass order")]
        public void PauseAndResumePreserveSeparateClocks()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());app.SceneReady();app.BeginDriving();app.Pause();Clock.Advance(10);app.Tick(new VehicleSample {pose=FixtureWorld.At(0)},.25);
                Assert.That(app.Current().clock.simulation_s,Is.EqualTo(0));Assert.That(app.Elapsed,Is.EqualTo(10));app.ResumePause();Assert.That(app.Phase,Is.EqualTo(AppPhase.Driving));
                TestData.Error("unsupported-capability",()=>app.OverridePhase(AppPhase.Complete,"QA unsupported jump"));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","G01-Launch"),Property("Oracle","No duplicate launch over an unfinished run; explicit incompatible resume selection is rejected, omitted values use the checkpoint")]
        public void DuplicateLaunchAndConflictingResumeSelection()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());TestData.Error("active-run",()=>app.NewRun(new LaunchSettings()));
                var selection=LaunchResolver.Resolve(new LaunchSettings(),null,new[]{"--qa-day","day-002"});TestData.Error("resume-selection-conflict",()=>app.Restore(selection));
                app.Restore();Assert.That(app.PlannedDrive().content.day_id,Is.EqualTo("day-001"));Assert.That(app.Current().segment_number,Is.EqualTo(2));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","G01-Launch"),Property("Oracle","Full JSON overlay then explicit CLI; non-QA CLI flags ignored, unknown QA flags rejected, fictitious identities only")]
        public void LaunchPrecedenceAndDummyIdentityBoundary()
        {
            var json=JsonRecords.Write(new LaunchSettings {day_id="day-json"});var value=LaunchResolver.Resolve(new LaunchSettings(),json,new[]{"-batchmode","--qa-day","day-cli","--qa-override-reason","QA override"});
            Assert.That(value.day_id,Is.EqualTo("day-cli"));Assert.That(value.applied_overrides,Does.Contain("full-json-document"));Assert.That(value.operator_override_reason,Is.EqualTo("QA override"));
            Assert.Throws<ContractException>(()=>DummyIdentity.Resolve("REAL-person"));Assert.Throws<ContractException>(()=>LaunchResolver.Resolve(new LaunchSettings(),null,new[]{"--qa-missing","value"}));
        }
        [Test,Category("AstraAdded"),Property("Requirement","G03-Schema"),Property("Oracle","Public snapshots are defensive copies; external mutation cannot change committed or live scientific plan")]
        public void SnapshotMutationDoesNotChangeOwnedState()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());string hash=app.Current().drive.sha256;var copy=app.Current();copy.drive.sha256=new string('0',64);var plan=app.PlannedDrive();plan.content.objects[0].appearance_u=0;
                Assert.That(app.Current().drive.sha256,Is.EqualTo(hash));Assert.That(JsonRecords.Hash(app.PlannedDrive().content),Is.EqualTo(app.PlannedDrive().content_id));
            }
        }
    }
}
