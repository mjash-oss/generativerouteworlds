using System;
using System.Linq;
using Popmem.Domain;

namespace Popmem.Application
{
    public static class StateValidation
    {
        public static void Journal(ProfileJournal journal,IStateStore store,string expectedSceneHash,string expectedParticipantKey)
        {
            Guard.Require(journal!=null&&journal.participant!=null&&journal.outbox!=null&&journal.launch_history!=null,"journal-shape","required journal members");
            Guard.Version(journal.schema_version,"ProfileJournal"); Guard.Require(journal.revision>=0,"revision","negative revision");
            var p=journal.participant; Guard.Version(p.schema_version,"ParticipantState"); Guard.Hash(p.participant_key,"participant key");
            Guard.Require(p.participant_key==expectedParticipantKey&&p.identity_kind=="DUMMY-NOT-AUTHENTICATION","identity-mismatch","wrong dummy profile");
            Guard.Require(p.earnings!=null&&p.completed_run_ids!=null&&p.completed_study_sessions!=null&&p.history!=null&&p.days!=null&&p.construction!=null,"participant-shape","missing ledger/history");
            Guard.Unique(p.days.Select(x=>x.world_id+"-"+x.day_id),"study day");
            foreach(var d in p.days) { Guard.Id(d.day_id,"day ID");Guard.Hash(d.day_sha256,"day hash");Guard.Require(d.study_day_ordinal>=1,"day-ordinal","study day ordinal"); var savedDay=ImmutableRecords.Get<DayManifest>(store,new ManifestRef(d.day_id,d.day_sha256,"day"),"day");Guard.Require(savedDay.day_id==d.day_id&&savedDay.world_id==d.world_id&&savedDay.study_day_ordinal==d.study_day_ordinal,"day-history","day history differs from immutable day"); }
            Guard.Unique(p.completed_run_ids,"completed run"); Guard.Unique(p.completed_study_sessions,"completed session");
            Guard.Unique(p.earnings.Select(x=>x.run_id),"earning run"); Guard.Unique(p.earnings.Select(x=>x.study_session_key),"earning session");
            Guard.Require(p.alias==DummyIdentity.Alias(p.participant_key,p.alias_nonce),"alias-mismatch","nonce and alias disagree");
            foreach(var e in p.earnings) Guard.Require(e.amount_cents>=0&&e.amount_cents<=15000&&p.completed_run_ids.Contains(e.run_id)&&p.completed_study_sessions.Contains(e.study_session_key),"earning-ledger","orphan/invalid earning");
            Guard.Require(p.completed_study_sessions.Count==p.earnings.Count,"session-tally","one ledger row per accepted session");
            Guard.Require(journal.outbox.Count<=1024,"outbox-limit","archive needs operator review");
            Guard.Unique(journal.outbox.Select(x=>x.payload_id),"outbox payload");
            foreach(var item in journal.outbox) {
                Guard.Hash(item.payload_sha256,"outbox hash"); Guard.Reference(item.payload,"payload"); Guard.EnumValue(item.state,"outbox state");
                Guard.Require(item.payload.sha256==item.payload_sha256&&item.attempts!=null,"outbox-hash","payload reference/hash or attempts invalid");
                var payload=ImmutableRecords.Get<ResultPayload>(store,item.payload,"payload");
                Guard.Require(payload.payload_id==item.payload_id&&payload.dummy_qa,"outbox-payload","payload identity mismatch");
                Guard.Require(payload.participant_key==p.participant_key&&payload.run_id==payload.checkpoint.run_id,"payload-participant","wrong dummy profile/run in outbox");
                Guard.Require(item.attempts.Count<=1024,"attempt-history-full","too many attempts");
                for(int i=0;i<item.attempts.Count;i++)Guard.Require(item.attempts[i].ordinal==i+1&&item.attempts[i].simulated,"attempt-order","invalid attempt provenance/order");
                if(item.state==OutboxStatus.Acknowledged) OutboxRules.CheckReceipt(item,item.receipt);
            }
            Guard.Require(OutboxRules.Pending(journal.outbox)<=OutboxRules.Capacity,"outbox-full","pending count exceeds declared capacity");
            var c=journal.checkpoint; if(c==null) return;
            Guard.Version(c.schema_version,"CheckpointState"); Guard.Id(c.run_id,"run_id"); Guard.Id(c.segment_id,"segment_id");
            Guard.EnumValue(c.phase,"checkpoint phase"); Guard.EnumValue(c.resume_phase,"resume phase");
            Guard.Require(c.segment_number>=1&&c.next_sequence>=0,"segment","invalid segment/sequence");
            var world=ImmutableRecords.Get<WorldManifest>(store,c.world,"world"); Validate.World(world);Guard.Require(c.world.id==world.world_id,"manifest-id","world reference ID differs");
            Guard.Require(world.scene_sha256==expectedSceneHash,"scene-mismatch","saved world does not match this fixture source stamp");
            var day=ImmutableRecords.Get<DayManifest>(store,c.day,"day"); Validate.Day(day,world);Guard.Require(c.day.id==day.day_id,"manifest-id","day reference ID differs");
            var drive=ImmutableRecords.Get<DriveManifest>(store,c.drive,"drive"); Validate.Drive(drive,world,day);Guard.Require(c.drive.id==drive.run_id,"manifest-id","drive reference ID differs");
            Guard.Require(drive.run_id==c.run_id&&drive.content_id==JsonRecords.Hash(drive.content),"drive-content","run/content identity mismatch");
            Guard.Require(drive.content.world.sha256==c.world.sha256&&drive.content.day.sha256==c.day.sha256,"checkpoint-parent","checkpoint and drive parents disagree");
            Guard.Require(c.clock!=null&&c.calls!=null&&c.instances!=null&&c.event_instances!=null&&c.exposures!=null&&c.incidents!=null&&c.responses!=null&&c.audit!=null&&c.telemetry_chunks!=null&&c.persistent_event_state!=null&&c.signal!=null,"checkpoint-shape","missing checkpoint state");
            Guard.Pose(c.safe_pose); Guard.Pose(c.actual_pose); Guard.Range(c.safe_s_m,0,world.route_length_m,"safe s"); Guard.Range(c.planned_s_m,0,world.route_length_m,"planned s"); Guard.Range(c.actual_s_m,0,world.route_length_m,"actual s"); Guard.Range(c.travel_progress,0,1,"travel progress");
            Guard.Range(c.clock.run_elapsed_s,0,double.MaxValue,"run elapsed"); Guard.Range(c.clock.simulation_s,0,double.MaxValue,"simulation time");
            Guard.Require(c.clock.domain=="run-monotonic-accumulated;restart-origin-reset","clock-domain","unsupported checkpoint clock");
            Guard.Require(world.edges.Any(x=>x.id==c.edge_id),"checkpoint-edge","unknown edge");
            double progress=drive.content.direction==TravelDirection.AtoB?c.planned_s_m/world.route_length_m:1-c.planned_s_m/world.route_length_m;
            Guard.Require(Math.Abs(progress-c.travel_progress)<1e-9,"checkpoint-progress","canonical and travel progress disagree");
            Guard.Require(world.checkpoints.Any(x=>Math.Abs(x.s_m-c.safe_s_m)<1e-9&&Math.Abs(x.pose.x_m-c.safe_pose.x_m)<1e-9&&Math.Abs(x.pose.z_m-c.safe_pose.z_m)<1e-9),"unsafe-checkpoint","safe pose must be an authored checkpoint");
            var expected=drive.content.objects.Select(x=>x.call_id).Concat(drive.content.events.Select(x=>x.call_id)).OrderBy(x=>x,StringComparer.Ordinal);
            Guard.Unique(c.calls.Select(x=>x.call_id),"checkpoint call");
            Guard.Require(c.calls.Select(x=>x.call_id).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(expected),"checkpoint-calls","missing or extra planned calls");
            foreach(var call in c.calls) { Guard.EnumValue(call.status,"call status"); Guard.Range(call.started_simulation_s,0,c.clock.simulation_s,"call start"); Guard.Range(call.completed_simulation_s,0,c.clock.simulation_s,"call end"); }
            Guard.Unique(c.responses.Select(x=>x.response_id),"response");
            Guard.Unique(c.instances.Select(x=>x.instance_id),"instance");
            foreach(var instance in c.instances) {
                Guard.Require(instance.run_id==c.run_id&&drive.content.objects.Any(x=>x.call_id==instance.planned.call_id),"instance-parent","instance not planned in this run");
                var planned=drive.content.objects.Single(x=>x.call_id==instance.planned.call_id);
                Guard.Require(JsonRecords.Hash(planned)==JsonRecords.Hash(instance.planned),"instance-plan","realization changed the frozen call");
            }
            Guard.Unique(c.event_instances.Select(x=>x.instance_id),"event instance");
            foreach(var instance in c.event_instances) {
                Guard.Version(instance.schema_version,"EventInstanceManifest");
                Guard.Require(instance.run_id==c.run_id&&drive.content.events.Any(x=>x.call_id==instance.planned.call_id),"event-instance-parent","unplanned event realization");
                Guard.Require(JsonRecords.Hash(instance.planned)==JsonRecords.Hash(drive.content.events.Single(x=>x.call_id==instance.planned.call_id)),"event-instance-plan","event plan changed");
                Guard.Pose(instance.pose);
            }
            foreach(var exposure in c.exposures) {
                Guard.Range(exposure.potential_duration_s,0,c.clock.simulation_s+1,"exposure duration");Guard.Range(exposure.closest_distance_m,0,1000000,"exposure distance");
                Guard.Require(c.calls.Any(x=>x.call_id==exposure.call_id),"exposure-reference","unknown exposure call");
                Guard.Require(!exposure.instantiated||(c.instances.Any(x=>x.instance_id==exposure.instance_id)||c.event_instances.Any(x=>x.instance_id==exposure.instance_id)),"exposure-instance","missing realization");
                Guard.Require(!exposure.criterion_eligible||(exposure.instantiated&&exposure.potentially_visible&&exposure.potential_duration_s>=.5),"exposure-criterion","planned membership is not exposure");
            }
            if(c.probe!=null) { var probe=ImmutableRecords.Get<ProbeManifest>(store,c.probe,"probe"); Validate.Probe(probe); }
            if(c.phase==AppPhase.Assay||c.phase==AppPhase.Complete) Guard.Require(c.probe!=null&&c.responses.Count==4,"probe-required","probe must be durable before display");
            Guard.Require(c.probe_index>=0&&c.probe_index<=4,"probe-index","index 0..4");
            for(int i=0;i<c.responses.Count;i++) {
                var r=c.responses[i]; Guard.Require(r.response_id==SeedDerivation.Hash(c.run_id,i.ToString(System.Globalization.CultureInfo.InvariantCulture),Assay.PromptVersion,"response"),"response-id","stable response identity differs"); Guard.Require(r.prompt_index==i&&r.run_id==c.run_id&&r.prompt_version==Assay.PromptVersion&&r.capture_type=="text","response-reference","response order/identity");
                Guard.Require(r.draft_text!=null&&r.final_text!=null&&r.draft_text.Length<=Assay.MaximumTextLength&&r.final_text.Length<=Assay.MaximumTextLength,"response-length","invalid text");
                if(i<c.probe_index) Guard.Require(r.submitted,"missing-response","earlier response not submitted");
                if(i>c.probe_index) Guard.Require(!r.submitted&&!r.displayed,"response-order","later response displayed/submitted prematurely");
            }
            if(c.report!=null) {
                var expectedReport=Scoring.Report(c.run_id,drive.overlay.mode,true,c.incidents,new ScorePolicy());
                Guard.Require(JsonRecords.Hash(expectedReport)==JsonRecords.Hash(c.report),"score-report","report disagrees with the incident ledger");
            }
            if(c.phase==AppPhase.Complete) {
                Assay.RequireComplete(c.responses,c.run_id);
                Guard.Require(p.completed_run_ids.Contains(c.run_id)&&journal.outbox.Any(x=>x.payload_id=="result-"+c.run_id),"completion-transaction","complete marker without ledger/outbox");
            }
            foreach(var reference in c.telemetry_chunks) ImmutableRecords.Get<TelemetryChunk>(store,reference,"telemetry");
        }
    }
}
