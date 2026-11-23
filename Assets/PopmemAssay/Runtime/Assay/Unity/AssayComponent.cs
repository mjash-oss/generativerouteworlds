using System;
using System.IO;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

namespace Popmem.Runtime.Assay.Unity
{
    [Serializable] public sealed class AssayStringEvent : UnityEvent<string> { }
    [Serializable] public sealed class AssayIndexEvent : UnityEvent<int> { }

    // Optional scene-facing convenience component. Playmaker can use Call Method and listen to UnityEvents.
    // Assign an existing UIDocument/PanelSettings explicitly; omit it for a custom external response UI.
    public sealed class AssayComponent : MonoBehaviour
    {
        public UIDocument document;
        public AssayIndexEvent promptChanged=new AssayIndexEvent();
        public UnityEvent completed=new UnityEvent();
        public AssayStringEvent failed=new AssayStringEvent();
        public string LastError { get; private set; }="";
        public int PromptIndex { get { return session==null?-1:session.PromptIndex; } }
        public bool IsComplete { get { return session!=null&&session.IsComplete; } }
        public string CurrentPrompt { get { return session==null||session.IsComplete?"":Popmem.Domain.Assay.Prompts()[session.PromptIndex]; } }
        public string CurrentResponseId { get { return session==null||session.IsComplete?"":session.CurrentResponse().response_id; } }
        public string DraftText { get { return session==null||session.IsComplete?"":session.CurrentResponse().draft_text; } }
        AssaySession session;
        AssayPresenter presenter;
        IStateStore ownedStore;
        string activeRun="";
        bool completionPublished,publishing;

        // Recommended C# binding when the host already owns a leased store. Does not own that store.
        public void Initialize(IStateStore store,IClock clock,string runId)
        {
            Guard.Require(session==null,"assay-already-bound","close the current assay before binding a different session");
            session=new AssaySession(store,clock,runId);activeRun=runId;completionPublished=false;
            if(document!=null) {
                presenter=new AssayPresenter(document.rootVisualElement,document.rootVisualElement,session,ReportError,PublishProgress);
                presenter.SetVisible(isActiveAndEnabled);
            }
            PublishProgress();
        }
        // Convenient string command for an FSM. Use a stable host run ID when resuming.
        public void BeginAssay(string runId)
        {
            Execute(()=> {
                if(session!=null) { Guard.Require(activeRun==runId,"assay-already-bound","close before binding another run");PublishProgress();return; }
                Guard.Id(runId,"assay run");
                var path=Path.Combine(UnityEngine.Application.persistentDataPath,"PopmemAssay",SeedDerivation.Hash(runId,"local-assay-directory"));
                var opened=new FileStateStore(path);
                ownedStore=opened;
                try { Initialize(opened,new ComponentClock(),runId); }
                catch { CloseAssay();throw; }
            });
        }
        public void SaveDraft(string text) { Execute(()=>{RequireSession();session.SaveDraft(text);}); }
        public void SubmitResponse(string text) { Submit(text,false); }
        public void ConfirmBlankResponse()
        {
            Execute(()=> {
                RequireSession();var response=session.CurrentResponse();
                Guard.Require(string.IsNullOrWhiteSpace(response.draft_text),"blank-changed","saved draft is no longer blank; use SubmitResponse");
                if(session.RetrySubmission(response.response_id,response.draft_text,true)){presenter?.Refresh();PublishProgress();}
            });
        }
        // Stable identity form for custom UI/event retries; it never submits the following prompt by mistake.
        public void SubmitById(string responseId,string text,bool confirmBlank)
        { Execute(()=>{RequireSession();if(session.RetrySubmission(responseId,text,confirmBlank)){presenter?.Refresh();PublishProgress();}}); }
        void Submit(string text,bool blank)
        { Execute(()=>{RequireSession();if(session.SubmitResponse(text,blank)){presenter?.Refresh();PublishProgress();}}); }
        public void RestoreAssay() { Execute(()=>{RequireSession();session.Restore();presenter?.Dispose();presenter=document==null?null:new AssayPresenter(document.rootVisualElement,document.rootVisualElement,session,ReportError,PublishProgress);presenter?.SetVisible(isActiveAndEnabled);PublishProgress();}); }
        public AssayState Snapshot() { RequireSession();return session.Snapshot(); }
        public void SaveCheckpoint() { Execute(()=>{RequireSession();session.SaveCheckpoint();}); }
        public void CloseAssay()
        { presenter?.Dispose();presenter=null;session?.Dispose();session=null;ownedStore?.Dispose();ownedStore=null;activeRun="";completionPublished=false; }
        void RequireSession() { Guard.Require(session!=null,"assay-not-bound","BeginAssay or Initialize first"); }
        void PublishProgress()
        {
            if(session==null||publishing)return;
            publishing=true;
            try {
                AssaySession observed=null;int observedIndex=-1;
                while(session!=null) {
                    var current=session;int index=current.PromptIndex;bool complete=current.IsComplete;
                    if(ReferenceEquals(current,observed)&&index==observedIndex)break;
                    observed=current;observedIndex=index;
                    bool notifyCompletion=complete&&!completionPublished;
                    // Mark before dispatch. Reentrant commands are published on the next loop only if state changed.
                    if(notifyCompletion)completionPublished=true;
                    promptChanged.Invoke(index);
                    if(notifyCompletion&&ReferenceEquals(session,current))completed.Invoke();
                }
            }finally { publishing=false; }
        }
        void Execute(Action command) { try { command();LastError=""; }catch(Exception error){ReportError(error);} }
        void ReportError(Exception error) { LastError=error is ContractException?((ContractException)error).Code:error.GetType().Name;failed.Invoke(LastError); }
        void OnApplicationPause(bool paused) { if(paused&&session!=null&&!session.DurabilityStopped)SaveCheckpoint(); }
        void OnEnable() { presenter?.SetVisible(true); }
        void OnDisable() { presenter?.SetVisible(false); }
        void OnDestroy() { try { if(session!=null&&!session.DurabilityStopped)SaveCheckpoint(); }finally { CloseAssay(); } }
        sealed class ComponentClock : IClock
        { public double MonotonicSeconds { get { return Time.realtimeSinceStartupAsDouble; } }public DateTimeOffset UtcNow { get { return DateTimeOffset.UtcNow; } } }
    }
}
