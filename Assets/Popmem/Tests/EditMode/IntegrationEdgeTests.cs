using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;
namespace Popmem.Tests
{
    [TestFixture] public sealed class IntegrationEdgeTests : StoreFixture
    {
        [Test,Category("AstraAdded"),Property("Requirement","R-EXAMPLES-SCHEMA"),Property("Oracle","Synthetic examples were authored as complete schema illustrations, NOT emitted by C#; deserialize all fields, verify exact parent checksums and public semantics without rewriting examples")]
        public void AuthoredExamplesDeserializeAndValidateAgainstPublicContract()
        {
            string examples=Path.Combine(TestData.Repo,"examples","synthetic-v1","authored-store");
            foreach(var file in Directory.GetFiles(examples,"*.json"))File.Copy(file,Path.Combine(DirectoryPath,Path.GetFileName(file)),false);
            var journal=Store.Read<ProfileJournal>("profile");var stamp=(string)JObject.Parse(File.ReadAllText(Path.Combine(TestData.Repo,"Assets","Popmem","Resources","FixtureStamp.json")))["scene_sha256"];
            Assert.DoesNotThrow(()=>StateValidation.Journal(journal,Store,stamp,DummyIdentity.Resolve("QA-001").participant_key));Assert.That(journal.checkpoint.responses.Count(x=>x.submitted),Is.EqualTo(4));
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-EDGE-SIMULTANEOUS"),Property("Oracle","An injected route-coordinate jump makes two trigger windows eligible in one tick; reverse execution order must keep each frozen call's class/identity, not consume a new RNG stream")]
        public void SimultaneousEligibilityRunsInEitherOrderWithoutResampling()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());app.SceneReady();app.BeginDriving();var planned=app.PlannedDrive();Clock.Advance(.25);
                app.Tick(new VehicleSample {pose=FixtureWorld.At(35),speed_mps=8,applied_assist="INJECTED trigger jump; NOT physical movement"},.25);
                var eligible=app.Current().calls.Where(x=>x.status==CallStatus.Eligible).Reverse().ToArray();Assert.That(eligible.Length,Is.EqualTo(2));
                foreach(var call in eligible){app.BeginCall(call.call_id);app.BindObject(call.call_id);}
                foreach(var instance in app.Current().instances)Assert.That(instance.planned.identity_id,Is.EqualTo(planned.content.objects.Single(x=>x.call_id==instance.planned.call_id).identity_id));
                Assert.That(app.Current().instances.Select(x=>x.planned.call_id),Is.EqualTo(new[]{"object-01","object-00"}));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","R-EDGE-REVERSE"),Property("Oracle","Full synthetic B-to-A traversal ends canonical s0, u0, travel_progress1, same world ID and all six frozen calls; no reversed world identity")]
        public void ReverseTraversalUsesCanonicalCoordinatesAndFrozenCalls()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings {direction=TravelDirection.BtoA});app.SceneReady();app.BeginDriving();TestData.Traverse(app,Clock,0);app.FinishDrive();
                Assert.That(app.Current().actual_s_m,Is.Zero);Assert.That(app.Current().travel_progress,Is.EqualTo(1));Assert.That(app.Current().instances.Count,Is.EqualTo(6));Assert.That(app.PlannedWorld().world_id,Is.EqualTo("compact-world-v1"));
                Assert.That(app.Current().signal.crossed,Is.True);Assert.That(app.Current().report.total_cents,Is.EqualTo(15000));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-EDGE-EXPOSURE"),Property("Oracle","Recovery retains eligible exposure evidence for old realization; recreated realization gets a distinct segment/instance and new zero-duration exposure record")]
        public void RestoreDoesNotEraseOrInventEligibleExposure()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());app.SceneReady();app.BeginDriving();TestData.Traverse(app,Clock,15);
                string old=app.Current().instances.Single().instance_id;app.Observe(old,.6,10,true);app.SaveCheckpoint();app.Restore();var rebound=app.BindObject("object-00",true);
                Assert.That(rebound.instance_id,Is.Not.EqualTo(old));var rows=app.Current().exposures.Where(x=>x.call_id=="object-00").ToArray();Assert.That(rows.Length,Is.EqualTo(2));
                Assert.That(rows.Single(x=>x.instance_id==old).criterion_eligible,Is.True);Assert.That(rows.Single(x=>x.instance_id==rebound.instance_id).criterion_eligible,Is.False);
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-EDGE-RESCUE"),Property("Oracle","Being somewhere on the route is insufficient: rescue must stop at the recorded safe checkpoint, not skip encounters by teleporting forward")]
        public void ArbitraryOnRouteRescueIsRejected()
        {
            using(var app=NewApp()) {
                app.NewRun(new LaunchSettings());app.SceneReady();app.BeginDriving();Clock.Advance(.25);app.Tick(new VehicleSample {pose=new PoseRecord(9,0,1),speed_mps=1},.25);
                Assert.That(app.Phase,Is.EqualTo(AppPhase.Recovery));TestData.Error("unsafe-rescue",()=>app.ConfirmRescue(new VehicleSample {pose=FixtureWorld.At(90)}));
                app.ConfirmRescue(new VehicleSample {pose=app.SafePose()});Assert.That(app.Current().planned_s_m,Is.Zero);
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","R-EDGE-DAY"),Property("Oracle","Same world/day ID cannot acquire a different ordinal; another ID cannot silently reuse an existing ordinal. Rejection leaves active plan unchanged.")]
        public void ConflictingStudyDayCannotAdvanceHistoryOrReplacePlan()
        {
            using(var app=NewApp()) {
                TestData.ToAssay(app,Clock);TestData.SubmitFour(app,Clock);app.Complete();string before=app.PlannedDrive().content_id;
                TestData.Error("day-conflict",()=>app.NewRun(new LaunchSettings {study_day_ordinal=2,session_id="session-002"}));
                TestData.Error("day-conflict",()=>app.NewRun(new LaunchSettings {day_id="day-002",session_id="session-002"}));
                Assert.That(app.PlannedDrive().content_id,Is.EqualTo(before));Assert.That(app.Snapshot().participant.construction.stage,Is.EqualTo(1));
            }
        }
    }
}
