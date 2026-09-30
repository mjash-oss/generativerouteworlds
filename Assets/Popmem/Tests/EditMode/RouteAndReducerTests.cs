using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Tests
{
    [TestFixture] public sealed class RouteAndReducerTests
    {
        [TestCase(35,0),TestCase(40,.5),TestCase(45,1)]
        [Category("SharedRequired"),Property("Requirement","G05-Fields"),Property("Oracle","Analytic linear ramp centred 40 with full width 10")]
        public void LinearEndpointsAndMidpoint(double coordinate,double expected)
        { Assert.That(ContextMath.Blend(new ContextDefinition {id="field-qa",midpoint=40,width=10},coordinate),Is.EqualTo(expected).Within(1e-12)); }
        [TestCase(35,.1),TestCase(40,.5),TestCase(45,.9)]
        [Category("SharedRequired"),Property("Requirement","G05-Fields"),Property("Oracle","logistic +/-ln(9) gives .1/.9, centre gives .5; width10 means 10-90%, tolerance 1e-12")]
        public void SigmoidConvention(double coordinate,double expected)
        {
            var field=new ContextDefinition {id="field-qa",midpoint=40,width=10,function=ContextFunction.Sigmoid1090,width_definition="10-90-percent"};
            Assert.That(ContextMath.Blend(field,coordinate),Is.EqualTo(expected).Within(1e-12));
        }
        [Test,Category("AstraAdded"),Property("Requirement","G05-Fields"),Property("Oracle","Stable sigmoid limits avoid overflow; step is a separate zero-width function; invalid widths/domains unsupported")]
        public void FieldExtremeAndWidthEdges()
        {
            var f=new ContextDefinition {id="field-qa",midpoint=40,width=10,function=ContextFunction.Sigmoid1090,width_definition="10-90-percent"};
            Assert.That(ContextMath.Blend(f,-1e300),Is.EqualTo(0));Assert.That(ContextMath.Blend(f,1e300),Is.EqualTo(1));
            f.width=0;Assert.Throws<ContractException>(()=>ContextMath.Blend(f,40));f.width=-1;Assert.Throws<ContractException>(()=>ContextMath.Blend(f,40));
            f.function=ContextFunction.Step;f.width=0;f.width_definition="declared-step";Assert.That(ContextMath.Blend(f,39.99),Is.EqualTo(0));Assert.That(ContextMath.Blend(f,40),Is.EqualTo(1));
            f.function=ContextFunction.Unsupported;Assert.Throws<ContractException>(()=>ContextMath.Blend(f,40));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G05-Zones"),Property("Oracle","First transition midpoint is half industrial/half commercial; zone weights are a convex mixture, intensity remains separate")]
        public void MixturesAndAmbiguousOverlap()
        {
            var w=FixtureWorld.Create(TestData.SceneHash);Assert.That(ContextMath.Weights(w,40),Is.EqualTo(new[]{.5,.5,0}));
            var p=ContextMath.PriorAt(w,40);Assert.That(p[0],Is.EqualTo(.425).Within(1e-12));Assert.That(p[1],Is.EqualTo(.45).Within(1e-12));Assert.That(p[2],Is.EqualTo(.125).Within(1e-12));
            w.passages[1].midpoint=42;TestData.Error("ambiguous-overlap",()=>Validate.World(w));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G05-Route"),Property("Oracle","Authored polyline lengths 40+20+60=120m; reverse at canonical90 has u=.75 and travel_progress=.25")]
        public void CanonicalCoordinatesRemainCanonicalInReverse()
        {
            var w=FixtureWorld.Create(TestData.SceneHash);var route=new FixtureRoute(w);var point=new PoseRecord(20,0,70);
            var forward=route.Query(point,"e2",TravelDirection.AtoB);var reverse=route.Query(point,"e2r",TravelDirection.BtoA);
            Assert.That(forward.s_m,Is.EqualTo(90).Within(1e-9));Assert.That(reverse.s_m,Is.EqualTo(90).Within(1e-9));Assert.That(reverse.u,Is.EqualTo(.75).Within(1e-12));Assert.That(reverse.travel_progress,Is.EqualTo(.25).Within(1e-12));
            Assert.That(reverse.edge_id,Is.EqualTo("e2r"));Assert.That(w.world_id,Is.EqualTo("compact-world-v1"));
        }
        [Test,Category("AstraAdded"),Property("Requirement","G05-Route"),Property("Oracle","Wrong branch has canonical junction s=40 but is not prescribed; local edge continuity prevents distant projection jumps")]
        public void WrongBranchAndContinuity()
        {
            var r=new FixtureRoute(FixtureWorld.Create(TestData.SceneHash));
            var branch=r.Query(new PoseRecord(-8,0,40),"branch",TravelDirection.AtoB);Assert.That(branch.s_m,Is.EqualTo(40));Assert.That(branch.recovery,Is.True);Assert.That(branch.on_route,Is.False);
            var distant=r.Query(new PoseRecord(20,0,90),"e0",TravelDirection.AtoB);Assert.That(distant.edge_id,Is.EqualTo("e0"));Assert.That(distant.recovery,Is.True);
            Assert.That(r.SafePoint(39,TravelDirection.AtoB).s_m,Is.EqualTo(30));Assert.That(r.SafePoint(72,TravelDirection.BtoA).s_m,Is.EqualTo(115));
        }
        [TestCase(0,RightOfWay.Actor),TestCase(3.999,RightOfWay.Actor),TestCase(4,RightOfWay.AllRed),TestCase(5,RightOfWay.Player),TestCase(8.999,RightOfWay.Player),TestCase(9,RightOfWay.AllRed),TestCase(10,RightOfWay.Actor)]
        [Category("SharedRequired"),Property("Requirement","G07-Signal"),Property("Oracle","Fixed 10s cycle: actor[0,4), allred[4,5), player[5,9), allred[9,10); no arrival rewrite")]
        public void SignalExactPhaseBoundaries(double seconds,RightOfWay expected)
        { Assert.That(Signals.State(new SignalPlan {signal_key=TestData.SceneHash},seconds),Is.EqualTo(expected)); }
        [Test,Category("SharedRequired"),Property("Requirement","G07-Signal"),Property("Oracle","One authoritative enum cannot grant both mutually exclusive permissions, including cycle wrap")]
        public void SignalMutualExclusionAcrossCycles()
        {
            var s=new SignalPlan {signal_key=TestData.SceneHash};for(int i=0;i<10000;i++)Assert.That(Signals.PlayerAllowed(s,i*.007)&&Signals.ActorAllowed(s,i*.007),Is.False);
            Assert.Throws<ContractException>(()=>Signals.State(s,-1));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G07-Calls"),Property("Oracle","Guide lifecycle planned/eligible/started/completed; recovery suppresses starts; interrupted starts cannot silently replay")]
        public void CallOnceRecoveryAndInterruptedExecution()
        {
            var c=new CallExecution {call_id="call-a"};Calls.Eligible(c,true,true);Assert.That(c.status,Is.EqualTo(CallStatus.Deferred));
            Calls.Eligible(c,true,false);Assert.That(c.status,Is.EqualTo(CallStatus.Eligible));Calls.Start(c,"segment-a",1);Assert.Throws<ContractException>(()=>Calls.Start(c,"segment-a",2));
            Calls.OnRestore(new[]{c});Assert.That(c.status,Is.EqualTo(CallStatus.Interrupted));Calls.Eligible(c,true,false);Assert.That(c.status,Is.EqualTo(CallStatus.Interrupted));
            Assert.That(Calls.Intersects(9,12,10,11),Is.True);Assert.That(Calls.Intersects(12,9,10,11),Is.True);
        }
        [Test,Category("SharedRequired"),Property("Requirement","G07-Events"),Property("Oracle","Descriptor vocabulary supports specified classes, but only roadside/pulse has an executor; unsupported never substitutes")]
        public void EventDescriptorsAndUnsupportedVariants()
        {
            var e=TestData.Content().events[0];Validate.Event(e,120);Assert.That(Calls.PulseCapability(e),Is.EqualTo(CapabilityStatus.Available));
            e.variant="bounce";Validate.Event(e,120);Assert.That(Calls.PulseCapability(e),Is.EqualTo(CapabilityStatus.Unsupported));
            e.variant="unapproved";Assert.Throws<ContractException>(()=>Validate.Event(e,120));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G07-History"),Property("Oracle","QA stage0 -> day1 stage1 -> same-day retry stage1 -> day3 stage3; explicit day regression rejected")]
        public void PersistentConstructionEvolvesOncePerExplicitDay()
        {
            var stub=new ConstructionStubExecutor();var a=stub.Observe(new PersistentEventState(),1);var retry=stub.Observe(a,1);var b=stub.Observe(retry,3);
            Assert.That(a.stage,Is.EqualTo(1));Assert.That(retry.stage,Is.EqualTo(1));Assert.That(b.stage,Is.EqualTo(3));Assert.That(b.identity_id,Is.EqualTo(a.identity_id));
            Assert.That(stub.Render(),Is.EqualTo(CapabilityStatus.Unsupported));Assert.Throws<ContractException>(()=>stub.Observe(b,2));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G07-Exposure"),Property("Oracle","Planned is not observed; require instantiated, in-frustum <=30m, cumulative .5s; no occlusion or attention claim")]
        public void ExposureEligibilityIsNotPlannedMembership()
        {
            var e=new ExposureRecord {call_id="object-a"};Exposure.Observe(e,.5,10,true,false);Assert.That(e.criterion_eligible,Is.False);
            Exposure.Observe(e,.25,20,true,true);Assert.That(e.criterion_eligible,Is.False);Exposure.Observe(e,.25,20,true,true);Assert.That(e.criterion_eligible,Is.True);
            Assert.That(e.occlusion_evidence,Is.EqualTo("not-measured"));Assert.That(e.interpretation,Is.EqualTo("not-attention-or-memory"));
            var far=new ExposureRecord();Exposure.Observe(far,.6,31,true,true);Assert.That(far.criterion_eligible,Is.False);
        }
        [TestCase(RunMode.Normal,15000),TestCase(RunMode.Challenge,15000),TestCase(RunMode.DrivingSchool,0),TestCase(RunMode.Fsd,5000),TestCase(RunMode.Passive,0)]
        [Category("SharedRequired"),Property("Requirement","G08-Scoring"),Property("Oracle","Fixed fare5000 cents + QA initial tip10000; school/passive0; FSD base-only5000")]
        public void HandCalculatedModeEarnings(RunMode mode,int cents)
        { Assert.That(Scoring.Report("run-qa",mode,true,Array.Empty<IncidentRecord>(),new ScorePolicy()).total_cents,Is.EqualTo(cents)); }
        [Test,Category("SharedRequired"),Property("Requirement","G08-Scoring"),Property("Oracle","Stop1000 + speed1500 + collision2500 + requestedGPS1000 =6000 tip deduction; mandatory rescue0; floor0")]
        public void IncidentLedgerSyntheticCategoriesAndBounds()
        {
            string[] categories={"stop-violation","speeding","collision","user-gps","mandatory-rescue"};var ledger=categories.Select((x,i)=>new IncidentRecord {incident_id="incident-"+i,category=x}).ToArray();
            Assert.That(Scoring.Report("run-qa",RunMode.Normal,true,ledger,new ScorePolicy()).total_cents,Is.EqualTo(9000));
            var many=Enumerable.Range(0,100).Select(i=>new IncidentRecord {incident_id="incident-"+i,category="collision"});Assert.That(Scoring.Report("run-qa",RunMode.Normal,true,many,new ScorePolicy()).tip_cents,Is.EqualTo(0));
            Assert.That(Scoring.Report("run-qa",RunMode.Normal,false,ledger,new ScorePolicy()).total_cents,Is.EqualTo(0));
            Assert.Throws<ContractException>(()=>Scoring.Report("run-qa",RunMode.Normal,true,new[]{ledger[0],ledger[0]},new ScorePolicy()));
        }
        [Test,Category("AstraAdded"),Property("Requirement","G08-Modes"),Property("Oracle","Capability false always disables non-Normal; Challenge additionally requires an earned unlock")]
        public void ModesRequireBothCapabilityAndUnlock()
        {
            var p=DummyIdentity.Resolve("QA-001");Assert.That(Modes.Eligible(RunMode.Challenge,p,true),Is.False);p.challenge_unlocked=true;
            Assert.That(Modes.Eligible(RunMode.Challenge,p,false),Is.False);Assert.That(Modes.Eligible(RunMode.Challenge,p,true),Is.True);Assert.That(Modes.Eligible(RunMode.Normal,p,false),Is.True);
        }
        [Test,Category("AstraAdded"),Property("Requirement","G08-Lifecycle"),Property("Oracle","No path Launch->Complete or Report->Complete; no restart from Complete; normal transitions explicitly declared")]
        public void InvalidPhaseEdgesCannotBypassAssay()
        {
            Assert.That(Lifecycle.CanTransition(AppPhase.Launch,AppPhase.Complete),Is.False);Assert.That(Lifecycle.CanTransition(AppPhase.Report,AppPhase.Complete),Is.False);Assert.That(Lifecycle.CanTransition(AppPhase.Complete,AppPhase.Driving),Is.False);
            Assert.That(Lifecycle.CanTransition(AppPhase.Report,AppPhase.Assay),Is.True);
        }
    }
}
