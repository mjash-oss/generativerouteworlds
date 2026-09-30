using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Tests
{
    public sealed class ManualClock : IClock
    {
        public double Now;
        public double MonotonicSeconds { get { return Now; } }
        public DateTimeOffset UtcNow { get { return new DateTimeOffset(2026,9,8,12,0,0,TimeSpan.Zero).AddSeconds(Now); } }
        public void Advance(double seconds) { Now+=seconds; }
    }
    public static class TestData
    {
        public static readonly string SceneHash=new string('a',64);
        public static string Repo
        {
            get {
                string fromEnvironment=Environment.GetEnvironmentVariable("POPMEM_REPO");if(!string.IsNullOrEmpty(fromEnvironment))return fromEnvironment;
#if UNITY_EDITOR
                return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,".."));
#else
                var directory=new DirectoryInfo(AppContext.BaseDirectory);
                while(directory!=null){if(File.Exists(Path.Combine(directory.FullName,"golden","seed-vectors.json")))return directory.FullName;directory=directory.Parent;}
                throw new InvalidOperationException("Set POPMEM_REPO to the candidate checkout");
#endif
            }
        }
        public static DriveContent Content(string day="day-001",int ordinal=1,string slot="slot-001",string appearanceSalt="",TravelDirection direction=TravelDirection.AtoB)
        {
            var p=DummyIdentity.Resolve("QA-001");var w=FixtureWorld.Create(SceneHash);var d=Planner.Day(p,w,day,ordinal);
            return Planner.Content(p,w,d,new ManifestRef(w.world_id,JsonRecords.Hash(w),"world"),new ManifestRef(d.day_id,JsonRecords.Hash(d),"day"),"session-001",slot,direction,appearanceSalt);
        }
        // INJECTED SYNTHETIC movement and executor, not Unity or FSD. Clock/pose steps are explicit test inputs.
        public static void Traverse(SessionApplication app,ManualClock clock,double end=120)
        {
            bool reverse=app.PlannedDrive().content.direction==TravelDirection.BtoA;double current=app.Current().actual_s_m;
            int steps=(int)Math.Abs(end-current);
            for(int i=0;i<steps;i++) {
                current+=reverse?-1:1;clock.Advance(.125);var pose=FixtureWorld.At(current);if(reverse)pose.yaw_deg+=180;
                app.Tick(new VehicleSample {pose=pose,speed_mps=8,applied_assist="INJECTED-TEST-POSE-NOT-NATIVE"},.125);
                Assert.That(app.Phase,Is.EqualTo(AppPhase.Driving),"test route must not accidentally enter recovery");
                foreach(var call in app.Current().calls.Where(x=>x.status==CallStatus.Eligible)) {
                    app.BeginCall(call.call_id);
                    if(app.PlannedDrive().content.objects.Any(x=>x.call_id==call.call_id))app.BindObject(call.call_id,false);
                    else app.BindEvent(call.call_id);
                }
            }
        }
        public static void ToAssay(SessionApplication app,ManualClock clock)
        { app.NewRun(new LaunchSettings());app.SceneReady();app.BeginDriving();Traverse(app,clock);app.FinishDrive();app.BeginAssay(); }
        public static void SubmitFour(SessionApplication app,ManualClock clock)
        { for(int i=0;i<4;i++){clock.Advance(1);app.SubmitResponse("DUMMY QA answer "+i,false);} }
        public static void Error(string code,TestDelegate action)
        { var e=Assert.Throws<ContractException>(action);Assert.That(e.Code,Is.EqualTo(code)); }
    }
    public abstract class StoreFixture
    {
        protected string DirectoryPath;protected FileStateStore Store;protected ManualClock Clock;
        [SetUp] public void Before()
        {
            string parent=Directory.Exists("/private/tmp")?"/private/tmp":Path.GetTempPath();
            DirectoryPath=Path.Combine(parent,"popmem-qa-test-"+Guid.NewGuid().ToString("N"));
            Store=new FileStateStore(DirectoryPath);Clock=new ManualClock();
        }
        protected SessionApplication NewApp() { return new SessionApplication(Store,Clock,TestData.SceneHash,DummyIdentity.Resolve("QA-001")); }
        [TearDown] public void After()
        {
            if(Store!=null)Store.Dispose();
            if(DirectoryPath!=null&&Path.GetFileName(DirectoryPath).StartsWith("popmem-qa-test-",StringComparison.Ordinal)&&Directory.Exists(DirectoryPath))Directory.Delete(DirectoryPath,true);
        }
    }
}
