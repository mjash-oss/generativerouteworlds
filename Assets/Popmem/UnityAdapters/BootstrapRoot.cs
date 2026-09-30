using System;
using System.Collections;
using System.IO;
using System.Linq;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.Profiling;

namespace Popmem.UnityAdapters
{
    [Serializable] public sealed class FixtureStamp { public int schema_version=1; public string scene_sha256=""; }
    [Serializable] public sealed class SmokeEvidence
    {
        public int schema_version=1; public bool dummy_qa=true, simulated_ack;
        public string run_id="",content_id="",journal_hash="",scope="native-scripted-fixture-not-human-input-not-vehicle-physics";
        public int submissions,instances,segments;
    }
    // The only composition root. Owns one profile lease, application, scene provider, input and presenter.
    // No singleton/service locator, DontDestroyOnLoad service, vendor API calls or background worker.
    public sealed class BootstrapRoot : MonoBehaviour, IFixtureHost
    {
        FileStateStore store; UnityClock clock; NativeSceneProvider provider; IDriverInput input;
        FixturePresenter presenter; TelemetryBuffer telemetry=new TelemetryBuffer(); bool disposed,localError; double lastCheckpoint;
        public SessionApplication App { get; private set; }
        public LaunchSettings Settings { get; private set; }
        public DurableDummyTransport Transport { get; private set; }
        public FixedFixture Fixture { get; private set; }
        public bool Loading { get; private set; }
        public FixturePresenter Presenter { get { return presenter; } }
        void Start()
        {
            try {
                UnityEngine.Application.runInBackground=true;
                Settings=new LaunchSettings();presenter=new FixturePresenter(gameObject,this);
                string[] args=Environment.GetCommandLineArgs();string json=null;
                for(int i=0;i<args.Length-1;i++) if(args[i]=="--qa-config")json=File.ReadAllText(args[i+1]);
                Settings=LaunchResolver.Resolve(new LaunchSettings(),json,args);
                var identity=new DevelopmentIdentityResolver().ResolveDummy(Settings.dummy_profile);
                var stampAsset=Resources.Load<TextAsset>("FixtureStamp"); Guard.Require(stampAsset!=null,"missing-fixture-stamp","FixtureStamp.json must match the frozen source set");
                var stamp=JsonRecords.Read<FixtureStamp>(stampAsset.text);Guard.Version(stamp.schema_version,"FixtureStamp");
                var root=Path.Combine(UnityEngine.Application.persistentDataPath,"PopmemDummyQA",identity.participant_key);
                clock=new UnityClock();store=new FileStateStore(root);App=new SessionApplication(store,clock,stamp.scene_sha256,identity);Transport=new DurableDummyTransport(store);
                presenter.Refresh();
                Debug.Log("POPMEM_DUMMY_ROOT "+root);
                if(Settings.smoke)StartCoroutine(Smoke());
                else if(Settings.resume)Launch(true);
            } catch(Exception e) { HandleError(e); }
        }
        public void Launch(bool restore)
        {
            Guard.Require(!Loading,"load-pending","wait for current native scene load");
            StartCoroutine(Load(restore));
        }
        IEnumerator Load(bool restore)
        {
            Loading=true;localError=false;
            if(input!=null){input.Dispose();input=null;}
            if(provider!=null) { provider.Dispose();if(provider.Unloading!=null)yield return provider.Unloading;provider=null; }
            Fixture=null;
            bool ok=true;try { if(restore)App.Restore(Settings);else App.NewRun(Settings); }catch(Exception e){HandleError(e);ok=false;}
            if(!ok){Loading=false;yield break;}
            provider=new NativeSceneProvider();presenter.Refresh(true);
            bool completed=false;
            try { provider.Load(App.PlannedWorld().scene_ref,fixture=> {
                try {
                    Fixture=fixture;fixture.Build(App.PlannedWorld(),App.PlannedDrive(),App.Current());
                    input=Settings.test_driver?(IDriverInput)new ScriptedFixtureDriver(fixture.Mover.Measure,App.Current,App.PlannedDrive()):new KeyboardDriverInput();
                    // Completed object instantiations are reconstructed from frozen calls, not sampled again.
                    var c=App.Current();foreach(var call in c.calls.Where(x=>x.status==CallStatus.Completed)) {
                        var plan=App.PlannedDrive().content.objects.FirstOrDefault(x=>x.call_id==call.call_id);if(plan==null)continue;
                        var view=fixture.InstantiateCall(plan);view.InstanceId=App.BindObject(call.call_id,true).instance_id;
                    }
                    App.SceneReady();lastCheckpoint=App.Elapsed;telemetry=new TelemetryBuffer();
                }catch(Exception e){HandleError(e);}finally{Loading=false;completed=true;presenter.Refresh(true);}
            },e=>{HandleError(e);Loading=false;completed=true;}); }
            catch(Exception e){HandleError(e);Loading=false;completed=true;}
            while(!completed&&!disposed)yield return null;
        }
        void Update()
        {
            if(disposed||App==null||Fixture==null||Loading||localError||App.DurabilityStopped)return;
            Profiler.BeginSample("POPMEM.ReferenceTick");
            try {
                bool drive=App.DrivingInputAllowed&&!presenter.HasTextFocus&&!presenter.ModalOwnsInput;
                input.SetEnabled(drive);double dt=Math.Min(.25,Math.Max(0,Time.unscaledDeltaTime));
                if(drive)Fixture.Mover.Step(input.Read(),dt);else Fixture.Mover.Hold();
                var before=App.Phase;var measured=Fixture.Mover.Measure();var q=App.Tick(measured,dt);
                if(App.Phase==AppPhase.Driving||App.Phase==AppPhase.Recovery) {
                    if(App.Phase==AppPhase.Driving)ExecuteEligibleCalls();
                    Fixture.Signal.Render(App.Current().clock.simulation_s);Fixture.Events.Tick(App.Current().clock.simulation_s);
                    Fixture.UpdateView((float)dt*6);Fixture.Observe(App,dt);
                    telemetry.Sample(App.Elapsed,skipped=>App.Telemetry(measured,q,skipped),App.SaveTelemetry);
                    if(before!=App.Phase||App.Elapsed-lastCheckpoint>=5) { Checkpoint();lastCheckpoint=App.Elapsed; }
                } else Fixture.UpdateView((float)dt*6);
                presenter.Refresh();
            }catch(Exception e){HandleError(e);}finally{Profiler.EndSample();}
        }
        void ExecuteEligibleCalls()
        {
            var drive=App.PlannedDrive();
            foreach(var call in App.Current().calls.Where(x=>x.status==CallStatus.Eligible)) {
                App.BeginCall(call.call_id);
                try {
                    var obj=drive.content.objects.FirstOrDefault(x=>x.call_id==call.call_id);
                    if(obj!=null) { var view=Fixture.InstantiateCall(obj);view.InstanceId=App.BindObject(call.call_id,false).instance_id; }
                    else {
                        var evt=drive.content.events.Single(x=>x.call_id==call.call_id);var site=App.PlannedWorld().event_sites.Single(x=>x.id==evt.site_id);
                        var result=Fixture.Events.Start(evt,site.pose);Guard.Require(result==CapabilityStatus.Available,"unsupported-event","planned event variant not executable");
                        Fixture.Events.InstanceId=App.BindEvent(call.call_id).instance_id;
                    }
                } catch(Exception e) {
                    if(!App.DurabilityStopped)App.FailCall(call.call_id,e is ContractException?((ContractException)e).Code:e.GetType().Name);
                    throw;
                }
            }
        }
        public void Checkpoint() { telemetry.Flush(App.SaveTelemetry);App.SaveCheckpoint();presenter.Notice("Checkpoint and telemetry checksums verified locally."); }
        public void Rescue() { Fixture.Mover.RestoreSafePose(App.SafePose());App.ConfirmRescue(Fixture.Mover.Measure()); }
        public void Finish() { telemetry.Flush(App.SaveTelemetry);App.FinishDrive(); }
        public void Complete() { telemetry.Flush(App.SaveTelemetry);App.Complete(); }
        public void Execute(Action action)
        {
            if(disposed)return;
            try{action();presenter.Refresh();}
            catch(ContractException e) when(App!=null&&!App.DurabilityStopped&&!Settings.smoke) { presenter.Error(e);Debug.LogWarning("POPMEM_COMMAND_REJECTED "+e.Code); }
            catch(Exception e){HandleError(e);}
        }
        void HandleError(Exception e)
        {
            localError=true;if(input!=null)input.SetEnabled(false);if(Fixture!=null)Fixture.Mover.Hold();
            string code=e is ContractException?((ContractException)e).Code:e.GetType().Name;
            Debug.LogError("POPMEM_SAFE_STOP "+code+"; details in operator UI; no response text logged");
            if(presenter!=null)presenter.Error(e);
            if(Settings!=null&&Settings.smoke) { Debug.LogError("POPMEM_SMOKE_FAIL "+code);UnityEngine.Application.Quit(2); }
        }
        IEnumerator Smoke()
        {
            // Native scripted journey, bounded by wall time. It does NOT certify human keyboard/text entry.
            Launch(Settings.resume);double deadline=Time.realtimeSinceStartupAsDouble+180;
            while(Loading&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            if(App.Phase==AppPhase.Ready)Execute(()=>App.BeginDriving());
            while(!localError&&Time.realtimeSinceStartupAsDouble<deadline) {
                if(App.Phase==AppPhase.Recovery){HandleError(new ContractException("smoke-unplanned-recovery","nominal test driver left the route; no automatic teleport may conceal this failure"));yield break;}
                if(App.Phase==AppPhase.Driving&&App.Current().travel_progress>=.995){Execute(()=>{Guard.Require(Fixture.RealizedCount==6&&App.Current().event_instances.Count==1,"smoke-executors","all six objects and representative event must actually instantiate");Finish();});break;}
                if(App.Phase==AppPhase.Report)break;
                yield return null;
            }
            if(localError)yield break;
            if(App.Phase!=AppPhase.Report){HandleError(new ContractException("smoke-timeout","scripted traversal did not reach report within 180 seconds"));yield break;}
            Launch(true);while(Loading&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
            if(localError)yield break;Execute(()=>App.BeginAssay());presenter.Refresh(true);yield return null;
            for(int i=0;i<4;i++) {
                var r=App.CurrentResponse();var field=presenter.ActiveField;
                if(field==null){HandleError(new ContractException("smoke-field","native multiline field missing"));yield break;}
                field.value="DUMMY QA response "+i+" — quotes \"water\", unicode 水\nsecond line"; // Native change event -> draft transaction.
                Execute(()=>App.RetrySubmission(r.response_id,field.value,false));presenter.Refresh(true);yield return null;
                if(localError)yield break;
            }
            Execute(Complete);if(localError)yield break;
            Execute(()=>{
                Transport.Failure=DummyFailure.Unavailable;App.FlushOne(Transport);
                Guard.Require(OutboxRules.Pending(App.Snapshot().outbox)==1,"smoke-unavailable","unavailable sink must retain the payload");
                Transport.Failure=DummyFailure.TimeoutAfterAccept;App.FlushOne(Transport);
                Guard.Require(OutboxRules.Pending(App.Snapshot().outbox)==1,"smoke-timeout-after","uncertain remote acceptance must remain queued");
                Transport.Failure=DummyFailure.None;App.FlushOne(Transport);
                var disk=store.Read<ProfileJournal>("profile");var stampAsset=Resources.Load<TextAsset>("FixtureStamp"); Guard.Require(stampAsset!=null,"missing-fixture-stamp","FixtureStamp.json must match the frozen source set");
                var stamp=JsonRecords.Read<FixtureStamp>(stampAsset.text);
                StateValidation.Journal(disk,store,stamp.scene_sha256,disk.participant.participant_key);
                Guard.Require(disk.checkpoint.responses.Count(x=>x.submitted)==4&&OutboxRules.Pending(disk.outbox)==0,"smoke-completeness","submissions/ack missing");
                var evidence=new SmokeEvidence { run_id=disk.checkpoint.run_id,content_id=App.PlannedDrive().content_id,journal_hash=JsonRecords.Hash(disk),submissions=4,instances=disk.checkpoint.instances.Count,segments=disk.checkpoint.segment_number,simulated_ack=true };
                store.Write("smoke",evidence);Guard.Require(store.Read<SmokeEvidence>("smoke").journal_hash==evidence.journal_hash,"smoke-evidence","disk readback mismatch");
                Debug.Log("POPMEM_SMOKE_PASS "+evidence.content_id);
            });
            if(!localError)UnityEngine.Application.Quit(0);
        }
        public void Quit()
        {
            if(App!=null&&App.HasCheckpoint&&!App.DurabilityStopped&&!localError)Checkpoint();
            UnityEngine.Application.Quit();
        }
        void OnApplicationPause(bool paused)
        { if(paused&&App!=null&&Fixture!=null&&!Loading&&!localError&&!App.DurabilityStopped)Execute(Checkpoint); }
        void OnApplicationQuit()
        { if(App!=null&&App.HasCheckpoint&&App.Phase!=AppPhase.Complete&&!App.DurabilityStopped&&!localError)try{telemetry.Flush(App.SaveTelemetry);App.SaveCheckpoint();}catch(Exception e){Debug.LogError("POPMEM_QUIT_SAVE_FAILED "+e.GetType().Name);} }
        void OnDestroy()
        {
            if(disposed)return;disposed=true;
            if(input!=null)input.Dispose();if(provider!=null)provider.Dispose();if(presenter!=null)presenter.Dispose();if(App!=null)App.Dispose();if(store!=null)store.Dispose();
        }
    }
}
