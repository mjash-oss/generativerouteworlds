using System;
using System.Collections.Generic;
using System.Linq;

namespace Popmem.Domain
{
    public static class Signals
    {
        public static RightOfWay State(SignalPlan plan,double simulationSeconds)
        {
            Validate.Signal(plan,120); Guard.Range(simulationSeconds,0,double.MaxValue,"simulation time");
            double period=plan.actor_go_s+plan.player_go_s+2*plan.clearance_s;
            double t=(simulationSeconds+plan.phase_offset_s)%period;
            if(t<plan.actor_go_s) return RightOfWay.Actor;
            if(t<plan.actor_go_s+plan.clearance_s) return RightOfWay.AllRed;
            if(t<plan.actor_go_s+plan.clearance_s+plan.player_go_s) return RightOfWay.Player;
            return RightOfWay.AllRed;
        }
        public static bool PlayerAllowed(SignalPlan p,double t) { return State(p,t)==RightOfWay.Player; }
        public static bool ActorAllowed(SignalPlan p,double t) { return State(p,t)==RightOfWay.Actor; }
    }
    public static class Calls
    {
        public static bool Intersects(double previous,double current,double min,double max)
        { Guard.Finite(previous,"previous s"); Guard.Finite(current,"current s"); return Math.Max(previous,current)>=min && Math.Min(previous,current)<=max; }
        public static bool Terminal(CallStatus status)
        { return status==CallStatus.Completed||status==CallStatus.Cancelled||status==CallStatus.Failed||status==CallStatus.Interrupted; }
        public static void Eligible(CallExecution call,bool intersects,bool recovering)
        {
            if(Terminal(call.status)||call.status==CallStatus.Started) return;
            if(recovering) { if(call.status==CallStatus.Eligible||intersects) call.status=CallStatus.Deferred; return; }
            if(intersects) call.status=CallStatus.Eligible;
        }
        public static void Start(CallExecution call,string segment,double simulationSeconds)
        {
            Guard.Require(call.status==CallStatus.Eligible,"call-transition","only eligible calls start");
            call.status=CallStatus.Started; call.started_segment=segment; call.started_simulation_s=simulationSeconds;
        }
        public static void End(CallExecution call,CallStatus outcome,double simulationSeconds,string reason)
        {
            Guard.Require(Terminal(outcome),"call-outcome","terminal outcome required");
            Guard.Require(call.status==CallStatus.Started||((outcome==CallStatus.Cancelled||outcome==CallStatus.Failed)&&!Terminal(call.status)),"call-transition","already terminal or not started");
            call.status=outcome; call.completed_simulation_s=simulationSeconds; call.reason=reason;
        }
        public static void OnRestore(IEnumerable<CallExecution> calls)
        {
            foreach(var call in calls)
            {
                if(call.status==CallStatus.Started) { call.status=CallStatus.Interrupted; call.reason="restart-unknown-execution;no-auto-replay-v1"; }
                else if(call.status==CallStatus.Eligible||call.status==CallStatus.Deferred) call.status=CallStatus.Planned;
            }
        }
        public static CapabilityStatus PulseCapability(EventCall call)
        { return call.event_class=="roadside"&&call.variant=="pulse"?CapabilityStatus.Available:CapabilityStatus.Unsupported; }
    }
    public static class Exposure
    {
        public static void Observe(ExposureRecord record,double durationSeconds,double distanceMetres,bool inFrustum,bool actuallyInstantiated)
        {
            Guard.Range(durationSeconds,0,1,"exposure sample duration"); Guard.Range(distanceMetres,0,1000000,"distance_m");
            if(!actuallyInstantiated) return;
            record.instantiated=true; record.closest_distance_m=Math.Min(record.closest_distance_m,distanceMetres);
            bool potential=inFrustum&&distanceMetres<=30;
            if(potential) { record.potentially_visible=true; record.potential_duration_s+=durationSeconds; }
            if(record.potential_duration_s>=.5) record.criterion_eligible=true;
        }
    }
    public static class HistoryReducer
    {
        // QA convention: explicit ordinal study days, one stage per elapsed study day, cap at 3.
        public static PersistentEventState Advance(PersistentEventState previous,int dayOrdinal)
        {
            Guard.Require(previous!=null,"history","missing persistent state"); Guard.Id(previous.identity_id,"construction identity");
            Guard.Require(dayOrdinal>=1&&dayOrdinal>=previous.last_day_ordinal,"day-regression","study day cannot move backwards");
            Guard.Require(previous.stage>=0&&previous.stage<=3,"construction-stage","stage 0..3");
            return new PersistentEventState { identity_id=previous.identity_id,event_class="construction",last_day_ordinal=dayOrdinal,
                stage=Math.Min(3,previous.stage+dayOrdinal-previous.last_day_ordinal) };
        }
    }
    public static class Scoring
    {
        public static ScoreReport Report(string run,RunMode mode,bool successful,IEnumerable<IncidentRecord> incidents,ScorePolicy policy)
        {
            Guard.Id(run,"score run"); Guard.EnumValue(mode,"score mode");
            Guard.Require(policy!=null&&policy.id=="fare-tip-qa-v1"&&policy.fare_cents==5000&&policy.maximum_tip_cents==10000,"scoring-policy","fixed fare/max tip or unsupported version");
            Guard.Require(policy.initial_tip_cents>=0&&policy.initial_tip_cents<=10000,"initial-tip","must be bounded");
            Guard.Require(policy.stop_violation_cents>=0&&policy.speeding_cents>=0&&policy.collision_cents>=0&&policy.requested_gps_cents>=0,"negative-deduction","deductions must be nonnegative");
            var entries=incidents.ToArray(); Guard.Unique(entries.Select(x=>x.incident_id),"incident");
            long deduction=0;
            foreach(var x in entries)
            {
                switch(x.category) {
                    case "stop-violation": deduction+=policy.stop_violation_cents; break;
                    case "speeding": deduction+=policy.speeding_cents; break;
                    case "collision": deduction+=policy.collision_cents; break;
                    case "user-gps": deduction+=policy.requested_gps_cents; break;
                    case "mandatory-rescue": break;
                    default: throw new ContractException("unknown-incident",x.category);
                }
            }
            int fare=0,tip=0;
            if(successful&&mode!=RunMode.DrivingSchool&&mode!=RunMode.Passive) {
                fare=policy.fare_cents;
                if(mode!=RunMode.Fsd) tip=(int)Math.Max(0,Math.Min(policy.maximum_tip_cents,policy.initial_tip_cents-deduction));
            }
            return new ScoreReport { run_id=run,mode=mode,successful=successful,policy_id=policy.id,fare_cents=fare,tip_cents=tip,total_cents=fare+tip };
        }
    }
    public static class Modes
    {
        public static bool Eligible(RunMode mode,ParticipantState p,bool fullModeCapability)
        {
            Guard.EnumValue(mode,"mode"); if(mode==RunMode.Normal) return true;
            if(!fullModeCapability) return false;
            return mode!=RunMode.Challenge || p.challenge_unlocked;
        }
    }
    public static class Assay
    {
        public const string PromptVersion="assay-1-v1";
        public const int MaximumTextLength=20000;
        public static string[] Prompts() { return new[] {
            "Summarize the route.",
            "Describe the different zones you remember along the route.",
            "Describe key moments you remember from your drives.",
            "Describe turn-by-turn directions to help a relief driver fill in for you." }; }
        public static ProbeManifest Probe() { return new ProbeManifest { prompts=Prompts() }; }
        public static void Draft(ResponseRecord r,string text,string utc,double elapsed,string segment)
        {
            Guard.Require(r.displayed&&!r.submitted,"response-phase","response must be displayed and unsubmitted");
            Guard.Require(text!=null&&text.Length<=MaximumTextLength,"response-length","maximum 20000 UTF-16 code units; no truncation");
            Guard.Range(elapsed,r.onset_elapsed_s,double.MaxValue,"response input elapsed");
            if(!r.has_first_input && text!=r.draft_text) { r.has_first_input=true; r.first_input_utc=utc; r.first_input_elapsed_s=elapsed; r.first_input_segment=segment; }
            r.draft_text=text;
        }
        public static bool Submit(ResponseRecord r,string text,bool confirmedBlank,string utc,double elapsed,string segment)
        {
            if(r.submitted) { Guard.Require(text==r.final_text,"submission-conflict","duplicate text differs from committed submission"); return false; }
            Guard.Require(!string.IsNullOrWhiteSpace(text)||confirmedBlank,"blank-confirmation","blank/whitespace requires explicit confirmation");
            Draft(r,text,utc,elapsed,segment); r.final_text=text; r.blank_confirmed=confirmedBlank; r.submitted=true;
            r.submitted_utc=utc; r.submitted_elapsed_s=elapsed; r.submission_segment=segment; return true;
        }
        public static void RequireComplete(IList<ResponseRecord> responses,string run)
        {
            Guard.Require(responses!=null&&responses.Count==4,"missing-response","exactly four submitted responses required");
            for(int i=0;i<4;i++)
            {
                var r=responses[i]; Guard.Require(r!=null&&r.run_id==run&&r.prompt_index==i&&r.prompt_version==PromptVersion&&r.capture_type=="text","response-identity","run/index/version/capture mismatch");
                Guard.Require(r.displayed&&r.submitted&&r.final_text!=null,"missing-response","response "+i+" not submitted");
                Guard.Require(!string.IsNullOrWhiteSpace(r.final_text)||r.blank_confirmed,"blank-confirmation","unconfirmed blank");
                Guard.Require(r.submitted_elapsed_s>=r.onset_elapsed_s&&(!r.has_first_input||(r.first_input_elapsed_s>=r.onset_elapsed_s&&r.first_input_elapsed_s<=r.submitted_elapsed_s)),"response-clock","response interval is invalid");
            }
        }
    }
    public static class Completion
    {
        public static string StudySessionKey(DriveManifest d) { return SeedDerivation.Hash(d.content.world.id,d.content.day_id,d.content.session_id,"study-session"); }
        // Mutates only an uncommitted application working copy. The enclosing profile journal is one disk transaction.
        public static bool Apply(ParticipantState p,CheckpointState c,DriveManifest drive)
        {
            Assay.RequireComplete(c.responses,drive.run_id);
            Guard.Require(c.report!=null&&c.report.run_id==drive.run_id&&c.report.successful,"incomplete-drive","successful report is required");
            if(p.completed_run_ids.Contains(drive.run_id)) return false;
            string session=StudySessionKey(drive);
            bool count=!c.is_qa_rerun;
            Guard.Require(!count||!p.completed_study_sessions.Contains(session),"completed-session","a new execution is not a second study session");
            p.completed_run_ids.Add(drive.run_id);
            if(count) {
                p.completed_study_sessions.Add(session);
                p.earnings.Add(new EarningEntry { run_id=drive.run_id,study_session_key=session,content_id=drive.content_id,amount_cents=c.report.total_cents });
                if(drive.overlay.mode==RunMode.Normal) p.challenge_unlocked=true;
            }
            p.history.Add(new SessionHistory { run_id=drive.run_id,day_id=drive.content.day_id,session_id=drive.content.session_id,content_id=drive.content_id,mode=drive.overlay.mode,counts_as_study_session=count,outcome=count?"completed":"qa-rerun-no-credit" });
            return true;
        }
    }
    public static class Lifecycle
    {
        public static bool CanTransition(AppPhase from,AppPhase to)
        {
            if(to==AppPhase.Error||to==AppPhase.Aborted) return from!=AppPhase.Complete;
            switch(from) {
                case AppPhase.Launch: return to==AppPhase.SceneLoading;
                case AppPhase.SceneLoading: return to==AppPhase.Ready;
                case AppPhase.Ready: return to==AppPhase.Driving;
                case AppPhase.Driving: return to==AppPhase.Report||to==AppPhase.Recovery||to==AppPhase.Paused;
                case AppPhase.Recovery: return to==AppPhase.Driving||to==AppPhase.Paused;
                case AppPhase.Paused: return to==AppPhase.Driving||to==AppPhase.Recovery;
                case AppPhase.Report: return to==AppPhase.Assay;
                case AppPhase.Assay: return to==AppPhase.Complete;
                default: return false;
            }
        }
        public static void Transition(CheckpointState c,AppPhase next)
        { Guard.Require(CanTransition(c.phase,next),"lifecycle",c.phase+" -> "+next); c.phase=next; }
    }
}
