using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Popmem.Domain;

namespace Popmem.Application
{
    // One profile, one writer, one active run. Commit authority is the profile journal.
    // In-memory tick state may lead the last checkpoint; commands copy -> persist -> publish.
    public sealed class SessionApplication : IResponseCapture, IDisposable
    {
        readonly IStateStore store; readonly IClock clock; readonly string sceneHash,participantKey;
        ProfileJournal journal; CheckpointState live;
        WorldManifest world; DayManifest day; DriveManifest drive; FixtureRoute route;
        double clockOrigin,elapsedBase;
        bool active,disposed,blocked;
        public AppPhase Phase { get { return blocked?AppPhase.Error:(!active?AppPhase.Launch:live.phase); } }
        public bool DurabilityStopped { get { return blocked; } }
        public bool HasCheckpoint { get { return journal.checkpoint!=null; } }
        public bool DrivingInputAllowed { get { return active&&!blocked&&live.phase==AppPhase.Driving; } }
        public SessionApplication(IStateStore store,IClock clock,string sceneHash,ParticipantState dummy)
        {
            this.store=store; this.clock=clock; this.sceneHash=sceneHash; participantKey=dummy.participant_key;
            Guard.Hash(sceneHash,"fixture stamp"); clockOrigin=clock.MonotonicSeconds;
            if(store.Exists("profile")) {
                journal=store.Read<ProfileJournal>("profile"); StateValidation.Journal(journal,store,sceneHash,participantKey);
                live=journal.checkpoint==null?null:JsonRecords.Copy(journal.checkpoint);
            } else {
                journal=new ProfileJournal { participant=JsonRecords.Copy(dummy) }; store.Write("profile",journal);
            }
        }
        public ProfileJournal Snapshot() { return JsonRecords.Copy(journal); }
        public CheckpointState Current() { return live==null?null:JsonRecords.Copy(live); }
        public DriveManifest PlannedDrive() { return drive==null?null:JsonRecords.Copy(drive); }
        public WorldManifest PlannedWorld() { return world==null?null:JsonRecords.Copy(world); }
        public double Elapsed { get { double delta=clock.MonotonicSeconds-clockOrigin; Guard.Range(delta,0,double.MaxValue,"monotonic clock regressed"); return elapsedBase+delta; } }
        string Utc { get { return clock.UtcNow.ToUniversalTime().ToString("O",CultureInfo.InvariantCulture); } }
        static string NewId(string prefix) { return prefix+Guid.NewGuid().ToString("N"); }
        public void NewRun(LaunchSettings settings)
        {
            var previousWorld=world;var previousDay=day;var previousDrive=drive;var previousRoute=route;
            double previousOrigin=clockOrigin,previousElapsedBase=elapsedBase;
            try {

            Ensure(); LaunchResolver.Validate(settings);
            Guard.Require(live==null||live.phase==AppPhase.Complete||live.phase==AppPhase.Aborted,"active-run","resume the unfinished run; do not overwrite it");
            Guard.Require(Modes.Eligible(settings.mode,journal.participant,false),"unavailable-mode","only Normal fixture gameplay is available");
            world=FixtureWorld.Create(sceneHash);
            day=Planner.Day(journal.participant,world,settings.day_id,settings.study_day_ordinal);
            var wr=ImmutableRecords.Put(store,"world",world.world_id,world);
            var dr=ImmutableRecords.Put(store,"day",day.day_id,day);
            var existingDay=journal.participant.days.SingleOrDefault(x=>x.day_id==day.day_id&&x.world_id==world.world_id);
            Guard.Require(!journal.participant.days.Any(x=>x.world_id==world.world_id&&x.study_day_ordinal==day.study_day_ordinal&&x.day_id!=day.day_id),"day-conflict","one study ordinal cannot silently acquire a different day ID");
            Guard.Require(existingDay==null||(existingDay.study_day_ordinal==day.study_day_ordinal&&existingDay.day_sha256==dr.sha256),"day-conflict","day ID already has different ordinal/settings; no silent evolution");
            var content=Planner.Content(journal.participant,world,day,wr,dr,settings.session_id,settings.content_slot,settings.direction);
            drive=new DriveManifest { run_id=NewId("run-"),content=content,content_id=JsonRecords.Hash(content),overlay=Planner.Overlay(content,settings.mode) };
            Validate.Drive(drive,world,day);
            bool rerun=!string.IsNullOrWhiteSpace(settings.qa_rerun_reason);
            Guard.Require(!journal.participant.completed_study_sessions.Contains(Completion.StudySessionKey(drive))||rerun,"completed-session","explicit QA rerun reason required; no second earnings/tally");
            var driveRef=ImmutableRecords.Put(store,"drive",drive.run_id,drive);
            route=new FixtureRoute(world); clockOrigin=clock.MonotonicSeconds; elapsedBase=0;
            double start=settings.direction==TravelDirection.AtoB?0:120;
            var startPose=FixtureWorld.At(start); if(settings.direction==TravelDirection.BtoA) startPose.yaw_deg+=180;
            var checkpoint=new CheckpointState { run_id=drive.run_id,segment_id=NewId("segment-"),phase=AppPhase.SceneLoading,
                world=wr,day=dr,drive=driveRef,safe_s_m=start,actual_s_m=start,planned_s_m=start,safe_pose=startPose,actual_pose=JsonRecords.Copy(startPose),
                edge_id=settings.direction==TravelDirection.AtoB?"e0":"e2r",is_qa_rerun=rerun,override_reason=settings.qa_rerun_reason };
            checkpoint.clock.utc=Utc;checkpoint.telemetry_segment=checkpoint.segment_id;
            foreach(var id in content.objects.Select(x=>x.call_id).Concat(content.events.Select(x=>x.call_id))) checkpoint.calls.Add(new CallExecution { call_id=id });
            foreach(var id in content.objects.Select(x=>x.call_id).Concat(content.events.Select(x=>x.call_id))) checkpoint.exposures.Add(new ExposureRecord { call_id=id });
            Transact(next=> {
                next.checkpoint=checkpoint;
                next.participant.construction=HistoryReducer.Advance(next.participant.construction,settings.study_day_ordinal);
                checkpoint.persistent_event_state=JsonRecords.Copy(next.participant.construction);
                AddAudit(checkpoint,"launch",settings.resolved_precedence+"; fields="+string.Join(",",settings.applied_overrides)+"; override="+settings.operator_override_reason,"launch-resolved");
                if(existingDay==null)next.participant.days.Add(new StudyDayRecord { day_id=day.day_id,world_id=world.world_id,day_sha256=dr.sha256,study_day_ordinal=day.study_day_ordinal });
                next.launch_history.Add(LaunchRecordFor(checkpoint,settings,"new-explicit-execution")); return true;
            });
            active=true;
        
            } catch {
                world=previousWorld;day=previousDay;drive=previousDrive;route=previousRoute;clockOrigin=previousOrigin;elapsedBase=previousElapsedBase;
                throw; // Disk uncertainty still blocks commands until Restore; an ordinary rejection leaves the old plan intact.
            }
        }

        public void Restore(LaunchSettings selection=null)
        {
            if(disposed) throw new ObjectDisposedException(nameof(SessionApplication));
            // Re-read disk even after a commit-uncertain failure. Do not retry a stale in-memory transaction.
            var restored=store.Read<ProfileJournal>("profile"); StateValidation.Journal(restored,store,sceneHash,participantKey);
            Guard.Require(restored.checkpoint!=null,"missing-checkpoint","no run to restore");
            if(selection!=null) {
                var previousDrive=ImmutableRecords.Get<DriveManifest>(store,restored.checkpoint.drive,"drive");
                var previousDay=ImmutableRecords.Get<DayManifest>(store,restored.checkpoint.day,"day");
                bool all=selection.applied_overrides.Contains("full-json-document");
                Func<string,bool> explicitField=name=>all||selection.applied_overrides.Contains(name);
                Guard.Require((!explicitField("--qa-day")||selection.day_id==previousDrive.content.day_id)&&
                    (!explicitField("--qa-day-ordinal")||selection.study_day_ordinal==previousDay.study_day_ordinal)&&
                    (!explicitField("--qa-session")||selection.session_id==previousDrive.content.session_id)&&
                    (!explicitField("--qa-slot")||selection.content_slot==previousDrive.content.content_slot)&&
                    (!explicitField("--qa-direction")||selection.direction==previousDrive.content.direction)&&
                    (!explicitField("--qa-mode")||selection.mode==previousDrive.overlay.mode),"resume-selection-conflict","explicit launch selection differs from immutable checkpoint; no phase/content overwrite");
            }
            journal=restored; live=JsonRecords.Copy(restored.checkpoint); blocked=false;
            world=ImmutableRecords.Get<WorldManifest>(store,live.world,"world"); day=ImmutableRecords.Get<DayManifest>(store,live.day,"day");
            drive=ImmutableRecords.Get<DriveManifest>(store,live.drive,"drive"); route=new FixtureRoute(world);
            elapsedBase=live.clock.run_elapsed_s; clockOrigin=clock.MonotonicSeconds;
            Transact(next=> {
                var c=next.checkpoint; string old=c.segment_id; c.segment_number++; c.segment_id=NewId("segment-"); c.telemetry_segment=c.segment_id; c.next_sequence=0;
                Calls.OnRestore(c.calls); c.actual_pose=JsonRecords.Copy(c.safe_pose); c.actual_s_m=c.safe_s_m; c.edge_id=route.Query(c.actual_pose,"",drive.content.direction).edge_id;
                if(c.phase==AppPhase.Driving||c.phase==AppPhase.Recovery||c.phase==AppPhase.Paused) { c.phase=AppPhase.Recovery; c.resume_phase=AppPhase.Driving; }
                if(c.phase==AppPhase.SceneLoading) c.phase=AppPhase.Ready;
                AddAudit(c,"interruption","restored-from="+old+"; monotonic origin reset; downtime excluded","restore"); next.launch_history.Add(LaunchRecordFor(c,selection,"checkpoint-authoritative-restore")); return true;
            });
            active=true;
        }
        public void SceneReady() { if(live.phase==AppPhase.SceneLoading) Transact(next=> { Lifecycle.Transition(next.checkpoint,AppPhase.Ready); AddAudit(next.checkpoint,"scene-ready","fixed native fixture loaded","ready"); return true; }); }
        public void BeginDriving() { Transact(next=> { Lifecycle.Transition(next.checkpoint,AppPhase.Driving); AddAudit(next.checkpoint,"drive-start","keyboard or labelled QA test driver","drive-start"); return true; }); }
        public void Pause()
        {
            Transact(next=> { var c=next.checkpoint; c.resume_phase=c.phase; Lifecycle.Transition(c,AppPhase.Paused); AddAudit(c,"pause","simulation paused; monotonic clock continues","pause"); return true; });
        }
        public void ResumePause()
        { Transact(next=> { var c=next.checkpoint; Lifecycle.Transition(c,c.resume_phase); AddAudit(c,"unpause","resume saved phase","unpause"); return true; }); }
        public void RerollAlias() { Transact(next=> { DummyIdentity.Reroll(next.participant); return true; }); }
        public void Abort(string reason)
        {
            Guard.Require(!string.IsNullOrWhiteSpace(reason),"override-reason","abort needs a reason");
            Transact(next=> { var c=next.checkpoint; Lifecycle.Transition(c,AppPhase.Aborted); c.override_reason=reason; AddAudit(c,"operator-abort",reason,"abort"); return true; });
        }
        public void OverridePhase(AppPhase phase,string reason)
        { throw new ContractException("unsupported-capability","arbitrary phase jumps cannot bypass assay or completion; use recorded abort/new execution"); }
        public RoutePosition Tick(VehicleSample sample,double deltaSeconds)
        {
            Ensure(); Guard.Require(active&&live!=null,"not-started","no active run"); Guard.Range(deltaSeconds,0,.25,"tick delta_seconds (clamp stalls at adapter)");
            Guard.Pose(sample.pose); Guard.Range(sample.speed_mps,0,100,"measured speed");
            var position=route.Query(sample.pose,live.edge_id,drive.content.direction);
            double previous=live.planned_s_m; live.actual_pose=JsonRecords.Copy(sample.pose); live.actual_s_m=position.s_m; live.edge_id=position.edge_id;
            if(live.phase==AppPhase.Driving||live.phase==AppPhase.Recovery) {
                live.clock.simulation_s+=deltaSeconds;
                if(live.phase==AppPhase.Driving&&position.recovery) {
                    Lifecycle.Transition(live,AppPhase.Recovery); AddAudit(live,"off-route","new scientific calls suppressed; actual exposure/time continue","off-route");
                }
                if(live.phase==AppPhase.Driving) {
                    live.planned_s_m=position.s_m; live.travel_progress=position.travel_progress;
                    var safe=route.SafePoint(position.s_m,drive.content.direction); live.safe_s_m=safe.s_m; live.safe_pose=JsonRecords.Copy(safe.pose);
                    if(drive.content.direction==TravelDirection.BtoA) live.safe_pose.yaw_deg+=180;
                }
                foreach(var call in live.calls) {
                    var obj=drive.content.objects.FirstOrDefault(x=>x.call_id==call.call_id);
                    var evt=drive.content.events.FirstOrDefault(x=>x.call_id==call.call_id);
                    double min=obj!=null?obj.trigger_min_s_m:evt.min_s_m,max=obj!=null?obj.trigger_max_s_m:evt.max_s_m;
                    Calls.Eligible(call,Calls.Intersects(previous,position.s_m,min,max),live.phase==AppPhase.Recovery);
                    if(evt!=null&&call.status==CallStatus.Started&&live.clock.simulation_s-call.started_simulation_s>=evt.expected_duration_s) Calls.End(call,CallStatus.Completed,live.clock.simulation_s,"duration-elapsed");
                }
                UpdateSignal(sample,position,previous,deltaSeconds);
            }
            live.clock.run_elapsed_s=Elapsed; live.clock.utc=Utc;
            return position;
        }
        void UpdateSignal(VehicleSample sample,RoutePosition pos,double previous,double dt)
        {
            var signal=drive.content.signals[0]; var e=live.signal; double signed=drive.content.direction==TravelDirection.AtoB?signal.s_m-pos.s_m:pos.s_m-signal.s_m;
            if(pos.on_route&&signed>=0&&signed<=6) {
                if(!e.arrived) { e.arrived=true; e.arrival_simulation_s=live.clock.simulation_s; AddAudit(live,"signal-arrival","measured approach","signal-arrival"); }
                if(sample.speed_mps<.2) { e.stopped=true; if(!Signals.PlayerAllowed(signal,live.clock.simulation_s)) e.wait_s+=dt; }
            }
            bool crossing=drive.content.direction==TravelDirection.AtoB?previous<signal.s_m&&pos.s_m>=signal.s_m:previous>signal.s_m&&pos.s_m<=signal.s_m;
            if(!e.crossed&&crossing&&pos.on_route&&live.phase==AppPhase.Driving) {
                e.crossed=true; e.crossing_simulation_s=live.clock.simulation_s; e.crossing_right_of_way=Signals.State(signal,live.clock.simulation_s);
                if(e.crossing_right_of_way!=RightOfWay.Player) {
                    live.incidents.Add(new IncidentRecord { incident_id=SeedDerivation.Hash(live.run_id,signal.signal_id,"stop-violation"),category="stop-violation",source="fixture-measured-crossing-v1",cue_id="stop-violation",elapsed_s=Elapsed,reason="crossed without player right of way" });
                    AddAudit(live,"incident","$10 QA tip deduction; right-of-way model authoritative","stop-violation");
                }
            }
        }
        public PoseRecord SafePose() { return JsonRecords.Copy(live.safe_pose); }
        public void ConfirmRescue(VehicleSample actualAfterRestore)
        {
            Guard.Require(live.phase==AppPhase.Recovery,"recovery-phase","not recovering");
            Guard.Require(actualAfterRestore!=null&&actualAfterRestore.pose!=null,"unsafe-rescue","missing measured restore");
            Guard.Require(Math.Abs(actualAfterRestore.pose.x_m-live.safe_pose.x_m)<=.1&&Math.Abs(actualAfterRestore.pose.z_m-live.safe_pose.z_m)<=.1&&actualAfterRestore.speed_mps<=.2,"unsafe-rescue","restore must reach recorded safe pose and stop, not an arbitrary route point");
            var q=route.Query(actualAfterRestore.pose,"",drive.content.direction); Guard.Require(q.on_route,"unsafe-rescue","measured restore is off route");
            Transact(next=> { var c=next.checkpoint; c.actual_pose=JsonRecords.Copy(actualAfterRestore.pose); c.planned_s_m=q.s_m; c.actual_s_m=q.s_m; c.edge_id=q.edge_id; c.travel_progress=q.travel_progress;
                c.incidents.Add(new IncidentRecord { incident_id=NewId("rescue-"),category="mandatory-rescue",source="DUMMY-scripted-safe-pose",elapsed_s=Elapsed,reason="operator recovery request; not user GPS" });
                Lifecycle.Transition(c,AppPhase.Driving); AddAudit(c,"mandatory-rescue","DUMMY teleport to recorded safe point; no GPS charge","rescue"); return true; });
        }
        public void RequestGps()
        {
            Transact(next=> { var c=next.checkpoint; Guard.Require(c.phase==AppPhase.Driving,"gps-phase","driving only");
                c.incidents.Add(new IncidentRecord { incident_id=NewId("gps-"),category="user-gps",source="explicit-user-request;diagnostic-arrow-only",elapsed_s=Elapsed });
                AddAudit(c,"user-gps","requested guidance is distinct from mandatory rescue","gps"); return true; });
        }
        public void BeginCall(string callId)
        {
            Transact(next=> { var c=next.checkpoint; Guard.Require(c.phase==AppPhase.Driving,"calls-suppressed","no new call during recovery/modal pause");
                Calls.Start(c.calls.Single(x=>x.call_id==callId),c.segment_id,c.clock.simulation_s); AddAudit(c,"call-start",callId,"call-start"); return true; });
        }
        public ObjectInstanceManifest BindObject(string callId,bool rehydrating=false)
        {
            return Transact(next=> {
                var c=next.checkpoint; var call=c.calls.Single(x=>x.call_id==callId);
                Guard.Require(rehydrating?call.status==CallStatus.Completed:call.status==CallStatus.Started,"object-binding","not a permitted realization");
                var plan=drive.content.objects.Single(x=>x.call_id==callId);
                string instanceId=SeedDerivation.Hash(c.run_id,c.segment_id,callId,"instance");
                Guard.Require(!c.instances.Any(x=>x.instance_id==instanceId),"duplicate-realization","already instantiated in this segment");
                var instance=new ObjectInstanceManifest { instance_id=instanceId,run_id=c.run_id,segment_id=c.segment_id,planned=JsonRecords.Copy(plan) };
                c.instances.Add(instance); call.instance_id=instanceId;
                var exposure=c.exposures.FirstOrDefault(x=>x.call_id==callId&&!x.instantiated);
                if(exposure==null) { exposure=new ExposureRecord { call_id=callId }; c.exposures.Add(exposure); }
                exposure.instance_id=instanceId; exposure.instantiated=true;
                if(!rehydrating) Calls.End(call,CallStatus.Completed,c.clock.simulation_s,"native-object-instantiated");
                AddAudit(c,rehydrating?"object-rehydrated":"object-instantiated",callId,"object"); return JsonRecords.Copy(instance);
            });
        }
        public EventInstanceManifest BindEvent(string callId)
        {
            return Transact(next=> {
                var c=next.checkpoint;var call=c.calls.Single(x=>x.call_id==callId);
                Guard.Require(call.status==CallStatus.Started,"event-bind","executor must have started the authorized event");
                string id=SeedDerivation.Hash(c.run_id,c.segment_id,callId,"event-instance");
                Guard.Require(!c.event_instances.Any(x=>x.instance_id==id),"duplicate-event-instance","once per segment");
                var plan=drive.content.events.Single(x=>x.call_id==callId);var site=world.event_sites.Single(x=>x.id==plan.site_id);
                var realization=new EventInstanceManifest { instance_id=id,run_id=c.run_id,segment_id=c.segment_id,planned=JsonRecords.Copy(plan),pose=JsonRecords.Copy(site.pose) };
                c.event_instances.Add(realization);call.instance_id=id;
                var exposure=c.exposures.Single(x=>x.call_id==callId&&!x.instantiated);exposure.instance_id=id;exposure.instantiated=true;
                AddAudit(c,"event-instantiated",callId,"event");return JsonRecords.Copy(realization);
            });
        }
        public void FailCall(string id,string reason)
        { Transact(next=> { var c=next.checkpoint; Calls.End(c.calls.Single(x=>x.call_id==id),CallStatus.Failed,c.clock.simulation_s,reason); AddAudit(c,"call-failed",id+":"+reason,"executor-failure"); return true; }); }
        public void Observe(string instanceId,double seconds,double distance,bool inFrustum)
        { Ensure(); var e=live.exposures.Single(x=>x.instance_id==instanceId); Exposure.Observe(e,seconds,distance,inFrustum,true); }
        public void FinishDrive()
        {
            Guard.Require(live.phase==AppPhase.Driving&&live.travel_progress>=.995,"unfinished-route","reach the destination on the prescribed route");
            Transact(next=> { var c=next.checkpoint;
                foreach(var call in c.calls) {
                    if(call.status==CallStatus.Started) Calls.End(call,CallStatus.Interrupted,c.clock.simulation_s,"drive-ended-during-call");
                    else if(!Calls.Terminal(call.status)) Calls.End(call,CallStatus.Cancelled,c.clock.simulation_s,"route-ended-without-execution");
                }
                c.report=Scoring.Report(c.run_id,drive.overlay.mode,true,c.incidents,new ScorePolicy()); Lifecycle.Transition(c,AppPhase.Report);
                AddAudit(c,"report","successful fixture drive; no reward until all four submissions are durable","report"); return true; });
        }
        public void BeginAssay()
        {
            Guard.Require(live.phase==AppPhase.Report,"assay-phase","report first");
            ProbeManifest probe=Assay.Probe(); Validate.Probe(probe);
            var reference=ImmutableRecords.Put(store,"probe",probe.assay_id,probe); // MUST precede display/onset transaction.
            Transact(next=> { var c=next.checkpoint; c.probe=reference; c.responses.Clear(); c.probe_index=0;
                for(int i=0;i<4;i++) c.responses.Add(new ResponseRecord { run_id=c.run_id,prompt_index=i,response_id=SeedDerivation.Hash(c.run_id,i.ToString(CultureInfo.InvariantCulture),Assay.PromptVersion,"response") });
                Lifecycle.Transition(c,AppPhase.Assay); Onset(c,0); return true; });
        }
        void Onset(CheckpointState c,int index)
        {
            var r=c.responses[index]; if(r.displayed) return;
            r.displayed=true; r.onset_utc=Utc; r.onset_elapsed_s=Elapsed; r.onset_segment=c.segment_id;
            AddAudit(c,"prompt-onset","index="+index+"; version="+Assay.PromptVersion,"assay-prompt");
        }
        public ResponseRecord CurrentResponse()
        {
            Guard.Require(live!=null&&live.phase==AppPhase.Assay&&live.probe_index<4,"response-phase","no pending prompt");
            return JsonRecords.Copy(live.responses[live.probe_index]);
        }
        public void SaveDraft(string text)
        { Transact(next=> { var c=next.checkpoint; Guard.Require(c.phase==AppPhase.Assay&&c.probe_index<4,"response-phase","assay only"); Assay.Draft(c.responses[c.probe_index],text,Utc,Elapsed,c.segment_id); return true; }); }
        public bool SubmitResponse(string text,bool confirmBlank)
        {
            return Transact(next=> {
                var c=next.checkpoint; Guard.Require(c.phase==AppPhase.Assay&&c.probe_index<4,"response-phase","no pending response");
                bool accepted=Assay.Submit(c.responses[c.probe_index],text,confirmBlank,Utc,Elapsed,c.segment_id);
                if(accepted) { AddAudit(c,"response-submitted","index="+c.probe_index+"; text-excluded-from-telemetry","submit"); c.probe_index++; if(c.probe_index<4) Onset(c,c.probe_index); }
                return accepted;
            });
        }
        // Idempotent retry by stable response identity, never interpreted as the following prompt.
        public bool RetrySubmission(string responseId,string text,bool confirmedBlank)
        {
            var r=live.responses.Single(x=>x.response_id==responseId);
            if(r.submitted) { Guard.Require(r.final_text==text,"submission-conflict","duplicate text differs"); return false; }
            Guard.Require(r.prompt_index==live.probe_index,"response-order","not the current prompt"); return SubmitResponse(text,confirmedBlank);
        }
        public bool Complete()
        {
            if(live.phase==AppPhase.Complete) return false;
            Guard.Require(live.phase==AppPhase.Assay,"completion-phase","assay must finish first");
            return Transact(next=> {
                var c=next.checkpoint; Assay.RequireComplete(c.responses,c.run_id);
                OutboxRules.RequireRoom(next.outbox);
                Completion.Apply(next.participant,c,drive); Lifecycle.Transition(c,AppPhase.Complete);
                AddAudit(c,"completion","responses + reward + study tally + outbox commit together","complete");
                string id="result-"+c.run_id;
                var payload=new ResultPayload { payload_id=id,participant_key=participantKey,run_id=c.run_id,content_id=drive.content_id,checkpoint=JsonRecords.Copy(c),probe=c.probe };
                var reference=ImmutableRecords.Put(store,"payload",id,payload);
                next.outbox.Add(new OutboxItem { payload_id=id,payload_sha256=reference.sha256,payload=reference }); return true;
            });
        }
        public void SaveCheckpoint() { Transact(next=>true); }
        public TelemetryRow Telemetry(VehicleSample vehicle,RoutePosition position,int skipped)
        {
            Ensure(); return new TelemetryRow { run_id=live.run_id,segment_id=live.segment_id,utc=Utc,sequence=live.next_sequence++,elapsed_s=Elapsed,simulation_s=live.clock.simulation_s,
                planned_s_m=live.planned_s_m,vehicle=JsonRecords.Copy(vehicle),route=JsonRecords.Copy(position),content_id=drive.content_id,zone_weights=ContextMath.Weights(world,position.s_m),phase=live.phase.ToString(),skipped_samples=skipped };
        }
        public void SaveTelemetry(TelemetryChunk chunk)
        {
            if(chunk.rows.Length==0) return;
            var reference=ImmutableRecords.Put(store,"telemetry","chunk-"+JsonRecords.Hash(chunk).Substring(0,16),chunk);
            Transact(next=> { next.checkpoint.telemetry_chunks.Add(reference); return true; });
        }
        public void FlushOne(IDataTransport transport)
        {
            Ensure(); var item=journal.outbox.FirstOrDefault(x=>x.state!=OutboxStatus.Acknowledged); if(item==null) return;
            string id=item.payload_id; string utc=Utc;
            Transact(next=> { var selected=next.outbox.Single(x=>x.payload_id==id);
                Guard.Require(selected.attempts.Count<1024,"attempt-history-full","operator archival review required; no history discarded");
                selected.state=OutboxStatus.Sending; selected.attempts.Add(new OutboxAttempt { ordinal=selected.attempts.Count+1,started_utc=utc }); return true; });
            var current=journal.outbox.Single(x=>x.payload_id==id);
            string body=JsonRecords.Write(ImmutableRecords.Get<ResultPayload>(store,current.payload,"payload"));
            TransportReceipt receipt=null; string result;
            try { receipt=transport.Send(id,current.payload_sha256,body); OutboxRules.CheckReceipt(current,receipt); result="acknowledged-simulated"; }
            catch(Exception e) when(e is ContractException || e is System.IO.IOException || e is TimeoutException) { result=e is ContractException?((ContractException)e).Code:e.GetType().Name; }
            Transact(next=> { var selected=next.outbox.Single(x=>x.payload_id==id); var attempt=selected.attempts.Last(); attempt.completed_utc=Utc; attempt.result=result;
                if(result=="acknowledged-simulated") { selected.state=OutboxStatus.Acknowledged; selected.receipt=receipt; }
                else selected.state=OutboxStatus.Pending;
                return true; });
        }
        T Transact<T>(Func<ProfileJournal,T> mutation)
        {
            Ensure(); var next=JsonRecords.Copy(journal);
            if(live!=null) next.checkpoint=JsonRecords.Copy(live);
            if(next.checkpoint!=null) { next.checkpoint.clock.run_elapsed_s=Elapsed; next.checkpoint.clock.utc=Utc; }
            T result=mutation(next); checked { next.revision++; }
            try { store.Write("profile",next); }
            catch { blocked=true; throw; } // A post-replace failure may already be committed; resume from disk.
            journal=next; live=next.checkpoint==null?null:JsonRecords.Copy(next.checkpoint); return result;
        }
        LaunchRecord LaunchRecordFor(CheckpointState c,LaunchSettings settings,string resolution)
        {
            return new LaunchRecord { run_id=c.run_id,segment_id=c.segment_id,utc=Utc,day_id=day.day_id,study_day_ordinal=day.study_day_ordinal,
                session_id=drive.content.session_id,content_slot=drive.content.content_slot,direction=drive.content.direction,mode=drive.overlay.mode,
                resolved_precedence=settings==null?"immutable checkpoint > omitted launcher values":settings.resolved_precedence,
                explicit_override_fields=settings==null?Array.Empty<string>():(string[])settings.applied_overrides.Clone(),
                override_reason=settings==null?"":settings.operator_override_reason+"; qa-rerun="+settings.qa_rerun_reason,
                resolution=resolution,test_driver=settings!=null&&settings.test_driver };
        }
        void AddAudit(CheckpointState c,string kind,string reason,string cue)
        { c.audit.Add(new AuditRecord { kind=kind,reason=reason,cue_id=cue,utc=Utc,elapsed_s=Elapsed,run_id=c.run_id,segment_id=c.segment_id,sequence=c.next_sequence++ }); }
        void Ensure() { if(disposed) throw new ObjectDisposedException(nameof(SessionApplication)); Guard.Require(!blocked,"durability-stopped","resolve storage fault and restore committed disk state before further commands"); }
        public void Dispose() { disposed=true; } // Synchronous store is owned and disposed by the composition root, not here.
    }
}
