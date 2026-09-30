using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Tests
{
    [TestFixture] public sealed class DeterminismTests
    {
        [Test,Category("SharedRequired"),Property("Requirement","G04-Seeds"),Property("Oracle","Pre-code Python hashlib/struct vectors, golden/seed-vectors.json; framing independently specified")]
        public void SeedGoldenVectorsMatchIndependentOracle()
        {
            foreach(var item in JArray.Parse(File.ReadAllText(Path.Combine(TestData.Repo,"golden","seed-vectors.json")))) {
                var parts=item["parts"].Values<string>().ToArray();string hash=SeedDerivation.Hash(parts);
                Assert.That(hash,Is.EqualTo((string)item["sha256"]));Assert.That(SeedDerivation.Uniform(hash),Is.EqualTo((double)item["uniform"]));
            }
        }
        [Test,Category("SharedRequired"),Property("Requirement","G04-Seeds"),Property("Oracle","Pre-code independent seed ledger and six hand-located priors; no C# expected generator")]
        public void PlanningMatchesFrozenIndependentSeedLedger()
        {
            var oracle=JObject.Parse(File.ReadAllText(Path.Combine(TestData.Repo,"golden","seed-ledger-qa-001.json")));var c=TestData.Content();
            Assert.That(c.base_drive,Is.EqualTo((string)oracle["base_drive"]));
            foreach(var obj in c.objects) {
                var expected=oracle["objects"].Single(x=>(string)x["call_id"]==obj.call_id);
                foreach(string field in new[]{"class_id","identity_id","class_key","identity_root","u_key","v_key","behaviour_key"})Assert.That(typeof(ObjectCall).GetField(field).GetValue(obj),Is.EqualTo((string)expected[field]),field);
                Assert.That(obj.appearance_u,Is.EqualTo((double)expected["appearance_u"]));Assert.That(obj.appearance_v,Is.EqualTo((double)expected["appearance_v"]));Assert.That(obj.behaviour_draw,Is.EqualTo((double)expected["behaviour_draw"]));
            }
        }
        [Test,Category("AstraAdded"),Property("Requirement","G04-Seeds"),Property("Oracle","Length framing distinguishes concatenation ambiguity; UTF-8 has no normalization; upper 53 bits define endpoints")]
        public void FramingUnicodeAndUniformEndpoints()
        {
            Assert.That(SeedDerivation.Hash("a","bc"),Is.Not.EqualTo(SeedDerivation.Hash("ab","c")));
            Assert.That(SeedDerivation.Hash("é"),Is.Not.EqualTo(SeedDerivation.Hash("e\u0301")));
            Assert.That(SeedDerivation.Uniform(new string('0',64)),Is.EqualTo(0));
            Assert.That(SeedDerivation.Uniform(new string('f',64)),Is.EqualTo(1-Math.Pow(2,-53)));
            Assert.Throws<ContractException>(()=>SeedDerivation.Hash((string)null));
        }
        [TestCase(0d,0),TestCase(.24999999999999997,0),TestCase(.25,1),TestCase(.25000000000000006,1),TestCase(.7499999999999999,1),TestCase(.75,2),TestCase(.7500000000000001,2),TestCase(.9999999999999999,2)]
        [Category("SharedRequired"),Property("Requirement","G06-Sampler"),Property("Oracle","Hand CDF [0,.25), [.25,.75), [.75,1); exact half-open threshold convention")]
        public void HandCalculatedCategoricalThresholds(double draw,int expected)
        { Assert.That(Categorical.Select(new[]{.25,.5,.25},draw),Is.EqualTo(expected)); }
        [Test,Category("SharedRequired"),Property("Requirement","G06-Sampler"),Property("Oracle","Zero-mass bins cannot be selected; last positive bin owns tolerated <=1e-12 rounding remainder")]
        public void DegenerateAndLastPositiveRoundingEdge()
        {
            Assert.That(Categorical.Select(new[]{0d,1,0},0),Is.EqualTo(1));Assert.That(Categorical.Select(new[]{0d,1,0},1-Math.Pow(2,-53)),Is.EqualTo(1));
            Assert.That(Categorical.Select(new[]{.5,.4999999999999,0},1-Math.Pow(2,-53)),Is.EqualTo(1));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G06-Sampler"),Property("Oracle","Guide 7/12: reject empty, negative, nonfinite, unnormalized and draw==1 inputs")]
        public void InvalidPriorsAndDrawsAreRejected()
        {
            foreach(var p in new[]{Array.Empty<double>(),new[]{-1d,2},new[]{double.NaN,1},new[]{double.PositiveInfinity},new[]{.2,.2},new[]{0d,0}})Assert.Throws<ContractException>(()=>Categorical.Select(p,.5));
            foreach(var draw in new[]{-0.01,1,double.NaN,double.PositiveInfinity})Assert.Throws<ContractException>(()=>Categorical.Select(new[]{1d},draw));
            Assert.Throws<ContractException>(()=>Categorical.Select(null,.5));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G04-Independence"),Property("Oracle","Metamorphic contract: alias nonce is not an input to any scientific stream or history reducer")]
        public void AliasDoesNotChangeScientificContentOrHistory()
        {
            var p=DummyIdentity.Resolve("QA-001");var w=FixtureWorld.Create(TestData.SceneHash);var day=Planner.Day(p,w,"day-001",1);
            Func<DriveContent> plan=()=>Planner.Content(p,w,day,new ManifestRef(w.world_id,JsonRecords.Hash(w),"world"),new ManifestRef(day.day_id,JsonRecords.Hash(day),"day"),"session-001","slot-001",TravelDirection.AtoB);
            string before=JsonRecords.Hash(plan()),history=JsonRecords.Hash(p.construction),key=p.participant_key;DummyIdentity.Reroll(p);
            Assert.That(JsonRecords.Hash(plan()),Is.EqualTo(before));Assert.That(p.participant_key,Is.EqualTo(key));Assert.That(p.alias_nonce,Is.EqualTo(1));Assert.That(JsonRecords.Hash(p.construction),Is.EqualTo(history));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G04-Independence"),Property("Oracle","Changing only independent appearance salt must leave class, behaviour, signal and event keys identical; required coupling-fault oracle")]
        public void AppearanceChangesDoNotMoveOtherStreams()
        {
            var a=TestData.Content();var b=TestData.Content(appearanceSalt:"added-render-coordinate-qa");
            Assert.That(b.objects.Select(x=>x.class_key),Is.EqualTo(a.objects.Select(x=>x.class_key)));
            Assert.That(b.objects.Select(x=>x.class_id),Is.EqualTo(a.objects.Select(x=>x.class_id)));
            Assert.That(b.objects.Select(x=>x.behaviour_key),Is.EqualTo(a.objects.Select(x=>x.behaviour_key)));
            Assert.That(b.events[0].event_key,Is.EqualTo(a.events[0].event_key));Assert.That(b.signals[0].signal_key,Is.EqualTo(a.signals[0].signal_key));
            Assert.That(b.objects[0].u_key,Is.Not.EqualTo(a.objects[0].u_key));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G04-Yoking"),Property("Oracle","Mode keys separate from base plan; independent slot changes base; object order irrelevant to identity lookup")]
        public void ReplayOrderModesAndIndependentSlots()
        {
            var a=TestData.Content();Assert.That(JsonRecords.Hash(TestData.Content()),Is.EqualTo(JsonRecords.Hash(a)));
            string original=JsonRecords.Hash(a);var normal=Planner.Overlay(a,RunMode.Normal);var challenge=Planner.Overlay(a,RunMode.Challenge);
            Assert.That(normal.mode_key,Is.Not.EqualTo(challenge.mode_key));Assert.That(JsonRecords.Hash(a),Is.EqualTo(original));
            var byId=a.objects.ToDictionary(x=>x.call_id,x=>x.identity_id);
            foreach(var o in a.objects.Reverse())Assert.That(o.identity_id,Is.EqualTo(byId[o.call_id]));
            Assert.That(TestData.Content(slot:"slot-002").base_drive,Is.Not.EqualTo(a.base_drive));
        }
        [Test,Category("AstraAdded"),Property("Requirement","G06-Catalogue"),Property("Oracle","An unused prior/catalogue entry is not part of an explicit prior's ordered probability vector")]
        public void UnrelatedCatalogueEntryCannotMoveExplicitDraws()
        {
            var w=FixtureWorld.Create(TestData.SceneHash);double[] before=ContextMath.PriorAt(w,20);
            w.priors=w.priors.Concat(new[]{new PriorRecord {id="unrelated",class_ids=new[]{"new-render-only-class"},probabilities=new[]{1d}}}).ToArray();
            Assert.That(ContextMath.PriorAt(w,20),Is.EqualTo(before));
            for(int i=0;i<100;i++)Assert.That(Categorical.Select(ContextMath.PriorAt(w,20),i/100d),Is.EqualTo(Categorical.Select(before,i/100d)));
        }
        [Test,Category("SharedRequired"),Property("Requirement","G06-Identity"),Property("Oracle","Persistent root excludes day/session, anonymous identity includes base/call; compare same identity whenever that class recurs")]
        public void PersistentAppearanceAcrossDaysAndAnonymousSeparation()
        {
            var seen=new System.Collections.Generic.Dictionary<string,ObjectCall>();string anon=TestData.Content().objects[1].identity_id;int repeats=0;
            for(int day=1;day<=64;day++) {
                var c=TestData.Content("day-"+day.ToString("D3"),day);var o=c.objects[0];
                if(seen.ContainsKey(o.identity_id)) { Assert.That(o.appearance_u,Is.EqualTo(seen[o.identity_id].appearance_u));Assert.That(o.appearance_v,Is.EqualTo(seen[o.identity_id].appearance_v));repeats++; }
                else seen.Add(o.identity_id,o);
                if(day>1)Assert.That(c.objects[1].identity_id,Is.Not.EqualTo(anon));
            }
            Assert.That(repeats,Is.GreaterThan(0),"pigeonhole: 64 draws and only three persistent class identities");
        }
        [Test,Category("SharedRequired"),Property("Requirement","G06-Envelopes"),Property("Oracle","QA defaults: industrial .85..1.15; others .9..1.1; bounded .65..95% brightness, fixed colour family")]
        public void BothAppearanceAxesRemainBoundedAndSeparated()
        {
            foreach(string id in new[]{"industrial","commercial","residential"}) {
                var e=AppearanceEnvelope.For(id);Assert.That(e.Scale(0),Is.EqualTo(id=="industrial"?.85:.9).Within(1e-12));Assert.That(e.Scale(1),Is.EqualTo(id=="industrial"?1.15:1.1).Within(1e-12));
                for(int i=0;i<=100;i++) {var rgb=e.Colour(i/100d);Assert.That(rgb.All(x=>x>=0&&x<=.95+1e-12),Is.True);if(id=="industrial")Assert.That(rgb[0]>rgb[1]&&rgb[1]>rgb[2],Is.True);if(id=="commercial")Assert.That(rgb[2]>rgb[1]&&rgb[1]>rgb[0],Is.True);if(id=="residential")Assert.That(rgb[1]>rgb[2]&&rgb[2]>rgb[0],Is.True);}
                Assert.Throws<ContractException>(()=>e.Scale(-.01));Assert.Throws<ContractException>(()=>e.Colour(double.NaN));
            }
        }
        [Test,Category("SharedRequired"),Category("Stochastic"),Property("Requirement","G11-Distribution"),Property("Oracle","Precommitted battery-00000..08191, N=8192, K=3, alpha=1e-6 EACH prior, Hoeffding simultaneous epsilon fixed before outcomes")]
        public void FixedBatteryDegenerateBalancedAndStronglySkewed()
        {
            const int n=8192;double epsilon=Math.Sqrt(Math.Log(6/1e-6)/(2*n));
            foreach(var prior in new[]{new[]{1d,0,0},new[]{1d/3,1d/3,1d/3},new[]{.9,.09,.01}}) {
                var count=new int[3];for(int i=0;i<n;i++)count[Categorical.Select(prior,SeedDerivation.Uniform(SeedDerivation.Hash("battery-"+i.ToString("D5",System.Globalization.CultureInfo.InvariantCulture),"class")))]++;
                TestContext.Out.WriteLine("fixed-battery prior="+string.Join(",",prior)+" counts="+string.Join(",",count)+" epsilon="+epsilon.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
                for(int k=0;k<3;k++)Assert.That(Math.Abs(count[k]/(double)n-prior[k]),Is.LessThanOrEqualTo(epsilon));
            }
        }
    }
}
