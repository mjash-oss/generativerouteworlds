using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Runtime.Assay
{
    public interface IAssaySession : IResponseCapture
    {
        int PromptIndex { get; }
        bool IsComplete { get; }
        bool RetrySubmission(string responseId,string text,bool confirmedBlank);
    }

    [Serializable] public sealed class AssayState
    {
        public int schema_version=1,segment_number=1,prompt_index;
        public long revision;
        public string run_id="",segment_id="",saved_utc="";
        public double elapsed_s;
        public ManifestRef probe;
        public List<ResponseRecord> responses=new List<ResponseRecord>();
    }

    // One explicitly supplied run, store and clock; no experiment planner or profile ledger.
    // A returned command has persisted before state/events may advance. The caller owns the store.
    public sealed class AssaySession : IAssaySession, IDisposable
    {
        readonly IStateStore store;
        readonly IClock clock;
        readonly string runId,key;
        AssayState state;
        double origin,elapsedBase;
        bool blocked,disposed;
        public int PromptIndex { get { Ensure(); return state.prompt_index; } }
        public bool IsComplete { get { Ensure(); return state.prompt_index==4; } }
        public bool DurabilityStopped { get { return blocked; } }
        public string StateKey { get { return key; } }
        public double Elapsed { get { double delta=clock.MonotonicSeconds-origin; Guard.Range(delta,0,double.MaxValue,"monotonic clock regressed"); return elapsedBase+delta; } }
        string Utc { get { return clock.UtcNow.ToUniversalTime().ToString("O",CultureInfo.InvariantCulture); } }

        public AssaySession(IStateStore store,IClock clock,string runId,string stateKey=null)
        {
            if(store==null)throw new ArgumentNullException(nameof(store));
            if(clock==null)throw new ArgumentNullException(nameof(clock));
            Guard.Id(runId,"assay run");this.store=store;this.clock=clock;this.runId=runId;
            key=stateKey??("assay_"+SeedDerivation.Hash(runId,"assay-journal-v1"));Guard.Id(key,"assay state key");
            if(store.Exists(key))Restore();
            else {
                origin=clock.MonotonicSeconds;
                // Immutable exact wording is durable before authorization to display any response.
                var probe=Popmem.Domain.Assay.Probe();
                var reference=ImmutableRecords.Put(store,"probe",probe.assay_id,probe);
                var next=new AssayState { run_id=runId,segment_id=NewSegment(),probe=reference };
                for(int i=0;i<4;i++)next.responses.Add(new ResponseRecord { run_id=runId,prompt_index=i,response_id=ResponseId(runId,i) });
                Onset(next,0);Commit(next);
            }
        }
        public AssayState Snapshot() { Ensure(); return JsonRecords.Copy(state); }
        public ProbeManifest Probe() { Ensure(); return ImmutableRecords.Get<ProbeManifest>(store,state.probe,"probe"); }
        public ResponseRecord CurrentResponse()
        { Ensure();Guard.Require(state.prompt_index<4,"response-phase","no pending prompt");return JsonRecords.Copy(state.responses[state.prompt_index]); }
        public void SaveDraft(string text)
        {
            var next=Working();RequirePending(next);
            Popmem.Domain.Assay.Draft(next.responses[next.prompt_index],text,Utc,Elapsed,next.segment_id);Commit(next);
        }
        public bool SubmitResponse(string text,bool confirmBlank)
        {
            Ensure();RequirePending(state);
            return RetrySubmission(state.responses[state.prompt_index].response_id,text,confirmBlank);
        }
        public bool RetrySubmission(string responseId,string text,bool confirmedBlank)
        {
            Ensure();Guard.Id(responseId,"response ID");
            var previous=state.responses.SingleOrDefault(r=>r.response_id==responseId);
            Guard.Require(previous!=null,"response-identity","response does not belong to this assay");
            if(previous.submitted) { Guard.Require(previous.final_text==text,"submission-conflict","duplicate text differs");return false; }
            Guard.Require(previous.prompt_index==state.prompt_index,"response-order","not the current prompt");
            var next=Working();var response=next.responses[next.prompt_index];
            Popmem.Domain.Assay.Submit(response,text,confirmedBlank,Utc,Elapsed,next.segment_id);
            next.prompt_index++;if(next.prompt_index<4)Onset(next,next.prompt_index);
            else Popmem.Domain.Assay.RequireComplete(next.responses,runId);
            Commit(next);return true;
        }
        public void SaveCheckpoint() { Commit(Working()); }
        public void Restore()
        {
            if(disposed)throw new ObjectDisposedException(nameof(AssaySession));
            blocked=true;
            var restored=store.Read<AssayState>(key);ValidateState(restored);
            var probe=ImmutableRecords.Get<ProbeManifest>(store,restored.probe,"probe");Popmem.Domain.Assay.ValidateProbe(probe);
            Guard.Require(restored.probe.id==probe.assay_id,"probe-identity","probe reference identity differs");
            elapsedBase=restored.elapsed_s;origin=clock.MonotonicSeconds;
            restored.segment_id=NewSegment();checked { restored.segment_number++; }
            // Commit before exposing a new restart segment; post-replace failures stay blocked.
            Commit(restored);blocked=false;
        }
        AssayState Working() { Ensure();return JsonRecords.Copy(state); }
        static void RequirePending(AssayState next) { Guard.Require(next.prompt_index<4,"response-phase","no pending prompt"); }
        void Onset(AssayState next,int index)
        {
            var r=next.responses[index];if(r.displayed)return;
            r.displayed=true;r.onset_utc=Utc;r.onset_elapsed_s=Elapsed;r.onset_segment=next.segment_id;
        }
        void Commit(AssayState next)
        {
            next.elapsed_s=Elapsed;next.saved_utc=Utc;checked { next.revision++; }
            ValidateState(next);
            try { store.Write(key,next); }
            catch { blocked=true;throw; }
            state=next;
        }
        void ValidateState(AssayState value)
        {
            Guard.Require(value!=null,"missing-assay","assay state");Guard.Version(value.schema_version,"AssayState");
            Guard.Require(value.run_id==runId,"assay-run-mismatch","saved assay belongs to another run");
            Guard.Require(value.segment_number>=1&&value.revision>=0,"assay-state","invalid revision/segment");Guard.Id(value.segment_id,"assay segment");
            Guard.Range(value.elapsed_s,0,double.MaxValue,"assay elapsed");RequireUtc(value.saved_utc);Guard.Reference(value.probe,"probe");
            Guard.Require(value.probe.id=="assay-1","probe-identity","exact assay probe identity required");
            Guard.Require(value.prompt_index>=0&&value.prompt_index<=4&&value.responses!=null&&value.responses.Count==4,"assay-state","exactly four ordered responses required");
            for(int i=0;i<4;i++) {
                var r=value.responses[i];
                Guard.Require(r!=null&&r.run_id==runId&&r.prompt_index==i&&r.response_id==ResponseId(runId,i)&&r.prompt_version==Popmem.Domain.Assay.PromptVersion&&r.capture_type=="text","response-identity","response identity differs");
                Guard.Require(r.draft_text!=null&&r.final_text!=null&&r.draft_text.Length<=Popmem.Domain.Assay.MaximumTextLength&&r.final_text.Length<=Popmem.Domain.Assay.MaximumTextLength,"response-length","invalid stored text");
                Guard.Require(r.submitted==(i<value.prompt_index)&&r.displayed==(i<=value.prompt_index),"response-order","stored display/submission order differs");
                Guard.Require((r.draft_text.Length==0||r.has_first_input)&&(r.submitted||r.final_text==""),"response-state","text without input evidence or final text before submission");
                if(r.displayed) { Guard.Range(r.onset_elapsed_s,0,value.elapsed_s,"response onset");Guard.Id(r.onset_segment,"onset segment");RequireUtc(r.onset_utc); }
                if(r.has_first_input) { Guard.Require(r.displayed,"response-clock","input before display");Guard.Range(r.first_input_elapsed_s,r.onset_elapsed_s,r.submitted?r.submitted_elapsed_s:value.elapsed_s,"response first input");Guard.Id(r.first_input_segment,"input segment");RequireUtc(r.first_input_utc); }
                if(r.submitted) { Guard.Range(r.submitted_elapsed_s,r.onset_elapsed_s,value.elapsed_s,"response submission");Guard.Require(r.draft_text==r.final_text&&(!string.IsNullOrWhiteSpace(r.final_text)||r.blank_confirmed),"response-state","invalid committed response");Guard.Id(r.submission_segment,"submission segment");RequireUtc(r.submitted_utc); }
                if(!r.displayed)Guard.Require(!r.has_first_input&&r.draft_text==""&&r.final_text=="","response-order","future response has input");
            }
            if(value.prompt_index==4)Popmem.Domain.Assay.RequireComplete(value.responses,runId);
        }
        static void RequireUtc(string value) { DateTimeOffset parsed;Guard.Require(DateTimeOffset.TryParseExact(value,"O",CultureInfo.InvariantCulture,DateTimeStyles.None,out parsed)&&parsed.Offset==TimeSpan.Zero,"response-clock","valid UTC correspondence required"); }
        static string ResponseId(string run,int index) { return SeedDerivation.Hash(run,index.ToString(CultureInfo.InvariantCulture),Popmem.Domain.Assay.PromptVersion,"response"); }
        static string NewSegment() { return "segment-"+Guid.NewGuid().ToString("N"); }
        void Ensure() { if(disposed)throw new ObjectDisposedException(nameof(AssaySession));Guard.Require(!blocked,"durability-stopped","restore committed assay state before further commands"); }
        public void Dispose() { disposed=true; }
    }
}
