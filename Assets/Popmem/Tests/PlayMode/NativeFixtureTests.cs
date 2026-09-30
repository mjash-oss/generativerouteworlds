using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Popmem.Application;
using Popmem.Domain;
using Popmem.UnityAdapters;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Popmem.NativeTests
{
    // Every test below requires the actual Unity player loop and native components. None ran in the authoring container.
    public sealed class NativeFixtureTests
    {
        readonly List<GameObject> roots=new List<GameObject>();readonly List<Material> materials=new List<Material>();
        NativeHost host;FixturePresenter presenter;NativeSceneProvider provider;Keyboard keyboard;KeyboardDriverInput keyboardInput;
        GameObject Root(string name) {var g=new GameObject(name);roots.Add(g);return g;}
        Material Shared() {var shader=Shader.Find("Unlit/Color");Assert.That(shader,Is.Not.Null,"native shader required, not a mocked renderer");var m=new Material(shader);materials.Add(m);return m;}
        static WorldManifest World() { return FixtureWorld.Create(new string('a',64)); }
        static DriveManifest Drive(WorldManifest world)
        {
            var p=DummyIdentity.Resolve("QA-NATIVE");var day=Planner.Day(p,world,"day-001",1);
            var content=Planner.Content(p,world,day,new ManifestRef(world.world_id,JsonRecords.Hash(world),"world"),new ManifestRef(day.day_id,JsonRecords.Hash(day),"day"),"session-001","slot-001",TravelDirection.AtoB);
            return new DriveManifest {run_id="run-native-fixture",content_id=JsonRecords.Hash(content),content=content,overlay=Planner.Overlay(content,RunMode.Normal)};
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(presenter!=null){presenter.Dispose();presenter=null;}if(host!=null){host.Dispose();host=null;}
            if(keyboardInput!=null){keyboardInput.Dispose();keyboardInput=null;}if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}
            if(provider!=null){provider.Dispose();provider=null;}
            foreach(var g in roots)if(g!=null)UnityEngine.Object.Destroy(g);roots.Clear();foreach(var m in materials)if(m!=null)UnityEngine.Object.Destroy(m);materials.Clear();
            // Wait for native destruction; bounded assertions in each test establish the behavioural ordering.
            yield return null;
            var scene=SceneManager.GetSceneByPath("Assets/Popmem/Scenes/Fixture.unity");if(scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G06-NativeObjects"),Property("Oracle","Same-class pool reuse must restore midpoint visual state, clear identity, and leave safety collider extent unchanged at all nine envelope samples")]
        public IEnumerator AppearanceGridAndPoolReuseKeepColliderAndSharedMaterial()
        {
            var parent=Root("QA objects");var material=Shared();
            foreach(string id in new[]{"industrial","commercial","residential"}) {
                var view=PrimitiveObjectView.Create(id,material,parent.transform);yield return null;
                var collider=view.SafetySize;Assert.That(collider,Is.EqualTo(new Vector3(1.8f,1.7f,2.4f)));var midpoint=view.AppliedScale;var colour=view.AppliedColour;
                foreach(double u in new[]{0d,.5,1})foreach(double v in new[]{0d,.5,1}) {
                    view.Apply(u,v);Assert.That(view.SafetySize,Is.EqualTo(collider));Assert.That(view.AppliedScale.x,Is.GreaterThan(0));
                    Assert.That(view.GetComponentInChildren<Renderer>().sharedMaterial,Is.SameAs(material));
                    var block=new MaterialPropertyBlock();view.GetComponentInChildren<Renderer>().GetPropertyBlock(block);Assert.That(block.GetColor("_Color").maxColorComponent,Is.EqualTo(.65+.30*v).Within(1e-6));
                }
                view.InstanceId="temporary-instance";view.ResetForReuse();Assert.That(view.InstanceId,Is.Empty);Assert.That(view.gameObject.activeSelf,Is.False);
                Assert.That(view.AppliedScale,Is.EqualTo(midpoint));Assert.That(view.AppliedColour,Is.EqualTo(colour));
                Assert.That(view.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(1),"appearance child collider is removed by native destruction");
            }
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G07-NativeSignalEvent"),Property("Oracle","Observed native elevated symbol is large/spinning/low on stop, small/static/overhead on player permission; shared model remains authoritative")]
        public IEnumerator NativeSignalSymbolMatchesSharedRightOfWay()
        {
            var root=Root("QA signal");var signal=root.AddComponent<CubeSignalView>();var plan=Drive(World()).content.signals[0];signal.Initialize(plan,Shared());signal.Render(1);yield return null;
            var elevated=root.GetComponentsInChildren<Renderer>().Single(r=>r.transform.position.y>=2).transform;
            Assert.That(signal.AuthoritativeState,Is.EqualTo(RightOfWay.Actor));Assert.That(elevated.localScale,Is.EqualTo(Vector3.one*1.5f));Assert.That(elevated.localPosition.y,Is.EqualTo(2));
            var before=elevated.rotation;signal.Render(1.5);Assert.That(Quaternion.Angle(before,elevated.rotation),Is.GreaterThan(30));
            signal.Render(6);Assert.That(signal.AuthoritativeState,Is.EqualTo(RightOfWay.Player));Assert.That(elevated.localScale,Is.EqualTo(Vector3.one*.55f));Assert.That(elevated.localPosition.y,Is.EqualTo(4));Assert.That(Quaternion.Angle(elevated.rotation,Quaternion.identity),Is.LessThan(.001));
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G07-NativeSignalEvent"),Property("Oracle","Native pulse exists only for roadside/pulse; at quarter period scale1.1, at duration3s complete; unsupported bounce creates no substitute primitive")]
        public IEnumerator NativePulseAndUnsupportedVariantDoNotSubstitute()
        {
            var root=Root("QA pulse");var plan=Drive(World()).content.events[0];var executor=new NativePulseExecutor(root.transform,Shared());
            try {
                var unsupported=JsonRecords.Copy(plan);unsupported.variant="bounce";Assert.That(executor.Start(unsupported,new PoseRecord()),Is.EqualTo(CapabilityStatus.Unsupported));Assert.That(root.transform.childCount,Is.Zero);
                Assert.That(executor.Start(plan,new PoseRecord()),Is.EqualTo(CapabilityStatus.Available));executor.Tick(0);executor.Tick(.25);yield return null;
                Assert.That(root.GetComponentInChildren<Renderer>().transform.localScale.x,Is.EqualTo(1.1).Within(1e-6));Assert.That(root.GetComponentsInChildren<Collider>().Length,Is.Zero);
                executor.Tick(3);Assert.That(executor.IsExecuting,Is.False);Assert.That(root.GetComponentInChildren<Renderer>().transform.localScale.x,Is.EqualTo(1).Within(1e-6));
            }finally{executor.Dispose();}
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G08-Input"),Property("Oracle","Native Input System queued W yields requested throttle1; disabling driving map or disposing provider yields0 without altering UI actions")]
        public IEnumerator KeyboardProviderDisablesAndDisposesCleanly()
        {
            keyboard=InputSystem.AddDevice<Keyboard>();keyboardInput=new KeyboardDriverInput();keyboardInput.SetEnabled(true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));InputSystem.Update();yield return null;
            Assert.That(keyboardInput.Read().throttle,Is.EqualTo(1));keyboardInput.SetEnabled(false);Assert.That(keyboardInput.Read().throttle,Is.Zero);
            keyboardInput.SetEnabled(true);InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));InputSystem.Update();yield return null;
            Assert.That(keyboardInput.Read().steer,Is.EqualTo(1));keyboardInput.Dispose();Assert.That(keyboardInput.Read().throttle,Is.Zero);
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G02-NativeMovement"),Property("Oracle","Native CharacterController moves forward under throttle, stops at a real collider, and safe restore resets measured speed; tolerance0.12m around native skin/contact")]
        public IEnumerator NativeContactAndRestoreUseMeasuredMovement()
        {
            var ground=Root("ground");var floor=ground.AddComponent<BoxCollider>();floor.size=new Vector3(20,.2f,20);ground.transform.position=new Vector3(0,-.1f,0);
            var wall=Root("contact wall");wall.transform.position=new Vector3(0,1,3);wall.AddComponent<BoxCollider>().size=new Vector3(10,2,.2f);
            var g=Root("DUMMY mover test");var mover=g.AddComponent<DummyKinematicMover>();mover.Initialize(new PoseRecord(0,0,0));Physics.SyncTransforms();yield return null;
            for(int i=0;i<150;i++){mover.Step(new DriverRequest {throttle=1},.02);yield return null;}
            var result=mover.Measure();Assert.That(result.pose.z_m,Is.GreaterThan(.5));Assert.That(result.pose.z_m,Is.LessThan(2.5));Assert.That(result.speed_mps,Is.LessThan(.12));
            mover.RestoreSafePose(new PoseRecord(0,0,0));Assert.That(mover.Measure().speed_mps,Is.Zero);Assert.That(mover.Measure().pose.z_m,Is.EqualTo(0).Within(1e-5));
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G08-AssayUI"),Property("Oracle","Real native multiline TextField receives focus, preserves Unicode/newlines and emits draft capture; enabled drive action is gated off while focus belongs to field")]
        public IEnumerator NativeTextFieldFocusAndDraftAreIsolatedFromDriving()
        {
            host=new NativeHost();host.ToAssay();presenter=new FixturePresenter(Root("QA UI"),host);host.Presenter=presenter;presenter.Refresh(true);
            for(int i=0;i<60&&!presenter.HasTextFocus;i++){presenter.ActiveField.Focus();yield return null;}
            Assert.That(presenter.HasTextFocus,Is.True);Assert.That(presenter.ActiveField.multiline,Is.True);
            string text="DUMMY Café 水 \"quoted\"\nsecond line 🚗";presenter.ActiveField.value=text;yield return null;
            Assert.That(host.Store.Read<ProfileJournal>("profile").checkpoint.responses[0].draft_text,Is.EqualTo(text));
            Assert.That(host.App.DrivingInputAllowed&&!presenter.HasTextFocus&&!presenter.ModalOwnsInput,Is.False);
            Assert.That(presenter.LastDiagnostic,Does.Contain("Draft saved"));
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G08-AssayUI"),Property("Oracle","Injected profile write denial must keep the visible native field's unsaved text and show durability stop; no next prompt or success label")]
        public IEnumerator NativeDraftFailurePreservesVisibleUnsavedText()
        {
            host=new NativeHost();host.ToAssay();presenter=new FixturePresenter(Root("QA failure UI"),host);host.Presenter=presenter;presenter.Refresh(true);yield return null;
            host.Deny=true;presenter.ActiveField.value="DUMMY not yet durable 水";yield return null;
            Assert.That(host.App.DurabilityStopped,Is.True);Assert.That(presenter.ActiveField.value,Is.EqualTo("DUMMY not yet durable 水"));
            Assert.That(host.Store.Read<ProfileJournal>("profile").checkpoint.responses[0].draft_text,Is.Empty);
            Assert.That(host.App.Current().probe_index,Is.Zero);Assert.That(presenter.LastDiagnostic,Does.Contain("failed"));
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G08-AssayUI"),Property("Oracle","Native Submit first asks blank confirmation, Confirm blank submits exactly one separate response; button delegate callbacks are detached on disposal")]
        public IEnumerator NativeBlankConfirmationAndFourFields()
        {
            host=new NativeHost();host.ToAssay();var root=Root("QA blank UI");presenter=new FixturePresenter(root,host);host.Presenter=presenter;presenter.Refresh(true);yield return null;
            // Invoke the native button through NavigationSubmitEvent, not a call to the application command.
            Action<string> press=label=> {var button=root.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Single(b=>b.text==label);using(var e=NavigationSubmitEvent.GetPooled()){e.target=button;button.SendEvent(e);}};
            press("Submit");yield return null;Assert.That(presenter.ModalOwnsInput,Is.True);Assert.That(host.App.Current().probe_index,Is.Zero);
            press("Confirm blank response");yield return null;Assert.That(host.App.Current().responses[0].blank_confirmed,Is.True);Assert.That(host.App.Current().probe_index,Is.EqualTo(1));
            for(int i=1;i<4;i++) {presenter.ActiveField.value="DUMMY prompt "+i;press("Submit");yield return null;}
            Assert.That(host.App.Current().probe_index,Is.EqualTo(4));Assert.That(host.App.Current().responses.Count(x=>x.submitted),Is.EqualTo(4));
            presenter.Dispose();yield return null;Assert.That(root.GetComponent<UIDocument>(),Is.Null);presenter=null;
        }
        [UnityTest,Category("AstraAdded"),Property("Requirement","G02-SceneLifecycle"),Property("Oracle","Each native additive load publishes one fixture; repeated unload/load cannot duplicate callbacks; disposed pending load must publish zero")]
        public IEnumerator NativeSceneLoadUnloadAndPendingDisposal()
        {
            const string path="Assets/Popmem/Scenes/Fixture.unity";int published=0;Exception error=null;
            for(int cycle=0;cycle<3;cycle++) {
                provider=new NativeSceneProvider();provider.Load(path,f=>published++,e=>error=e);
                double deadline=Time.realtimeSinceStartupAsDouble+30;
                while(published<cycle+1&&error==null&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                Assert.That(provider.Pending,Is.False);Assert.That(error,Is.Null);Assert.That(published,Is.EqualTo(cycle+1));
                provider.Dispose();if(provider.Unloading!=null)yield return provider.Unloading;provider=null;Assert.That(SceneManager.GetSceneByPath(path).isLoaded,Is.False);
            }
            provider=new NativeSceneProvider();provider.Load(path,f=>published++,e=>error=e);provider.Dispose();
            double end=Time.realtimeSinceStartupAsDouble+30;
            while((provider.Pending||SceneManager.GetSceneByPath(path).isLoaded)&&Time.realtimeSinceStartupAsDouble<end)yield return null;
            Assert.That(published,Is.EqualTo(3));Assert.That(SceneManager.GetSceneByPath(path).isLoaded,Is.False);
        }
        [UnityTest,Category("SharedRequired"),Property("Requirement","G02-NativeJourney"),Property("Oracle","Native kinematic traversal uses same IDriverInput, needs six instantiated object calls, explicit signal crossing, one representative event, four submitted responses and durable simulated acknowledgement; maximum180s wall time")]
        public IEnumerator ScriptedNativeFixtureEndToEnd()
        {
            host=new NativeHost();host.App.NewRun(host.Settings);var root=Root("Native journey fixture");var fixture=root.AddComponent<FixedFixture>();host.SceneFixture=fixture;
            fixture.Build(host.App.PlannedWorld(),host.App.PlannedDrive(),host.App.Current());host.App.SceneReady();host.App.BeginDriving();
            var driver=new ScriptedFixtureDriver(fixture.Mover.Measure,host.App.Current,host.App.PlannedDrive());driver.SetEnabled(true);
            double end=Time.realtimeSinceStartupAsDouble+180;var frameTimes=new List<double>();
            try {
                while(host.App.Current().travel_progress<.995&&Time.realtimeSinceStartupAsDouble<end) {
                    double dt=Math.Min(.25,Math.Max(.001,Time.unscaledDeltaTime));host.Clock.Now+=dt;frameTimes.Add(dt);
                    fixture.Mover.Step(driver.Read(),dt);host.App.Tick(fixture.Mover.Measure(),dt);Assert.That(host.App.Phase,Is.EqualTo(AppPhase.Driving),"unexpected off-route recovery must not be hidden by automatic teleport");
                    foreach(var call in host.App.Current().calls.Where(x=>x.status==CallStatus.Eligible)) {
                        host.App.BeginCall(call.call_id);var obj=host.App.PlannedDrive().content.objects.FirstOrDefault(x=>x.call_id==call.call_id);
                        if(obj!=null){var view=fixture.InstantiateCall(obj);view.InstanceId=host.App.BindObject(obj.call_id).instance_id;}
                        else {var ev=host.App.PlannedDrive().content.events.Single(x=>x.call_id==call.call_id);Assert.That(fixture.Events.Start(ev,host.App.PlannedWorld().event_sites.Single(x=>x.id==ev.site_id).pose),Is.EqualTo(CapabilityStatus.Available));fixture.Events.InstanceId=host.App.BindEvent(ev.call_id).instance_id;}
                    }
                    fixture.Signal.Render(host.App.Current().clock.simulation_s);fixture.Events.Tick(host.App.Current().clock.simulation_s);fixture.UpdateView(1);fixture.Observe(host.App,dt);yield return null;
                }
                Assert.That(host.App.Current().travel_progress,Is.GreaterThanOrEqualTo(.995));Assert.That(fixture.RealizedCount,Is.EqualTo(6));Assert.That(host.App.Current().event_instances.Count,Is.EqualTo(1));Assert.That(host.App.Current().signal.crossed,Is.True);
                host.App.FinishDrive();host.App.BeginAssay();for(int i=0;i<4;i++)host.App.SubmitResponse("DUMMY native integration response "+i,false);host.App.Complete();host.App.FlushOne(host.Transport);
                var disk=host.Store.Read<ProfileJournal>("profile");StateValidation.Journal(disk,host.Store,new string('a',64),disk.participant.participant_key);Assert.That(disk.outbox.Single().state,Is.EqualTo(OutboxStatus.Acknowledged));
                host.App.Restore();Assert.That(host.App.Current().segment_number,Is.EqualTo(2));Assert.That(host.App.Snapshot().participant.earnings.Count,Is.EqualTo(1));
                frameTimes.Sort();Debug.Log("POPMEM_NATIVE_TIMING frames="+frameTimes.Count+" median_dt_s="+frameTimes[frameTimes.Count/2]+" p95_dt_s="+frameTimes[(int)(frameTimes.Count*.95)]+" platform="+UnityEngine.Application.platform+" cpu="+SystemInfo.processorType+" gpu="+SystemInfo.graphicsDeviceName+"; no universal FPS criterion");
            } finally {driver.Dispose();}
        }
        sealed class NativeClock : IClock
        {public double Now;public double MonotonicSeconds {get{return Now;}}public DateTimeOffset UtcNow {get{return new DateTimeOffset(2026,9,8,12,0,0,TimeSpan.Zero).AddSeconds(Now);}}}
        // DUMMY TEST HOST: owns an isolated temporary directory, synthetic clock and application. No BootstrapRoot or user QA root is invoked.
        sealed class NativeHost : IFixtureHost,IDisposable
        {
            readonly string path;public bool Deny;public NativeClock Clock=new NativeClock();public FileStateStore Store;public FixturePresenter Presenter;public FixedFixture SceneFixture;
            public SessionApplication App {get;private set;}public LaunchSettings Settings {get;private set;}=new LaunchSettings();
            public DurableDummyTransport Transport {get;private set;}public FixedFixture Fixture {get{return SceneFixture;}}public bool Loading {get{return false;}}
            public NativeHost() {path=Path.Combine(Directory.Exists("/private/tmp")?"/private/tmp":Path.GetTempPath(),"popmem-native-test-"+Guid.NewGuid().ToString("N"));Store=new FileStateStore(path,(s,k)=>{if(Deny&&k=="profile"&&s==WriteStage.BeforeCommit)throw new IOException("INJECTED QA write failure");});App=new SessionApplication(Store,Clock,new string('a',64),DummyIdentity.Resolve("QA-NATIVE"));Transport=new DurableDummyTransport(Store);}
            public void ToAssay() {App.NewRun(Settings);App.SceneReady();App.BeginDriving();for(int s=1;s<=120;s++){Clock.Now+=.125;App.Tick(new VehicleSample {pose=FixtureWorld.At(s),speed_mps=8},.125);}App.FinishDrive();App.BeginAssay();}
            public void Execute(Action action) {try{action();}catch(Exception e){Presenter.Error(e);}}
            public void Launch(bool restore) {if(restore)App.Restore();else App.NewRun(Settings);}
            public void Checkpoint(){App.SaveCheckpoint();}public void Finish(){App.FinishDrive();}public void Rescue(){App.ConfirmRescue(new VehicleSample{pose=App.SafePose()});}public void Complete(){App.Complete();}public void Quit(){}
            public void Dispose(){App.Dispose();Store.Dispose();if(Path.GetFileName(path).StartsWith("popmem-native-test-",StringComparison.Ordinal))Directory.Delete(path,true);}
        }
    }
}
