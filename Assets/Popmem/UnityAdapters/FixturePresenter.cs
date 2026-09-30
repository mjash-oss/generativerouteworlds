using System;
using System.Collections.Generic;
using System.Linq;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.UIElements;

namespace Popmem.UnityAdapters
{
    // Native UI Toolkit only. The presenter holds unsaved text in memory on failure, not in telemetry.
    public sealed class FixturePresenter : IDisposable
    {
        readonly UIDocument document; readonly PanelSettings panel; readonly IFixtureHost owner;
        readonly VisualElement content,actions;readonly Label status,diagnostic;
        readonly Dictionary<string,string> unsaved=new Dictionary<string,string>(StringComparer.Ordinal);
        readonly List<Action> detach=new List<Action>(); string key=""; TextField response; bool disposed,confirmingBlank;
        public bool HasTextFocus
        {
            get {
                var p=document.rootVisualElement.panel;if(p==null)return false;
                var focused=p.focusController.focusedElement as VisualElement;
                for(var element=focused;element!=null;element=element.parent)if(element is TextField)return true;
                return false;
            }
        }
        public bool ModalOwnsInput { get { return confirmingBlank; } }
        public TextField ActiveField { get { return response; } }
        public string LastDiagnostic { get { return diagnostic.text; } }
        public FixturePresenter(GameObject root,IFixtureHost owner)
        {
            this.owner=owner;panel=ScriptableObject.CreateInstance<PanelSettings>();panel.name="QA Runtime Panel";panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;panel.referenceResolution=new Vector2Int(1280,800);
            panel.themeStyleSheet=Resources.Load<ThemeStyleSheet>("FixtureTheme");
            document=root.AddComponent<UIDocument>();document.panelSettings=panel;document.visualTreeAsset=Resources.Load<VisualTreeAsset>("FixtureUI");
            Guard.Require(document.visualTreeAsset!=null&&panel.themeStyleSheet!=null,"missing-ui-asset","FixtureUI / FixtureTheme required");
            document.rootVisualElement.styleSheets.Add(Resources.Load<StyleSheet>("FixtureUI"));
            content=document.rootVisualElement.Q<ScrollView>("content");actions=document.rootVisualElement.Q<VisualElement>("actions");status=document.rootVisualElement.Q<Label>("status");diagnostic=document.rootVisualElement.Q<Label>("diagnostic");
        }
        public void Refresh(bool force=false)
        {
            if(disposed||owner.App==null)return;var app=owner.App;var c=app.Current();var phase=app.Phase;
            status.text=phase+" · "+owner.Settings.dummy_profile+(c==null?"":" · canonical s="+c.actual_s_m.ToString("F1")+" m · segment "+c.segment_number);
            if(phase==AppPhase.Error)return; // preserve the actual field and in-memory text, even after a failed save.
            string next=phase+":"+(c==null?0:c.probe_index)+":"+owner.Loading;
            if(!force&&key==next)return;key=next;ClearBindings();content.Clear();actions.Clear();response=null;confirmingBlank=false;
            if(owner.Loading) { Text("Loading the fixed native fixture…");return; }
            switch(phase) {
                case AppPhase.Launch:
                    Text("Configured local profile: "+owner.Settings.dummy_profile+" / "+owner.Settings.day_id+" / "+owner.Settings.session_id+" / "+owner.Settings.direction);
                    Text("Alias: "+app.Snapshot().participant.alias+". Display codes are not unique or authentication.");
                    Text("W accelerate · S or Space brake · A/D steer. Follow A → B (or configured reverse). Stay within 8 m/s. Large spinning cube = stop; small static overhead cube = go. A wrong branch pauses planned progress; use safe recovery.");
                    Button("New planned run",()=>owner.Launch(false));if(app.HasCheckpoint)Button("Resume saved run",()=>owner.Launch(true));
                    Button("Reroll alias",()=>{app.RerollAlias();Refresh(true);});
                    Text("Unavailable gameplay: Driving School, Challenge, FSD, Passive. Their policy/unlock reducers are reference logic only.");break;
                case AppPhase.Ready:
                    Text("Fixed QA world ready. Scene loading and all manifests have been saved. This mover is not calibrated vehicle physics.");Button("Begin driving",()=>app.BeginDriving());break;
                case AppPhase.Driving:
                    Text("W accelerate · S/Space brake · A/D steer. White posts mark A/B. Yellow/blue/green posts identify zones. Red-brown branch is a wrong turn.");
                    Button("Pause",()=>app.Pause());Button("Save checkpoint",()=>owner.Checkpoint());Button("Restore checkpoint",()=>owner.Launch(true));Button("Finish at destination",()=>owner.Finish());
                    Button("Requested GPS ($10 QA tip)",()=>app.RequestGps());Button("Appearance grid (pause)",()=>{app.Pause();owner.Fixture.GridView=true;});break;
                case AppPhase.Recovery:
                    Text("New scientific calls are suppressed. Actual time, pose and potential visibility continue. Recovery is a labelled dummy safe-pose restore, not A* or FSD.");Button("Restore safe pose",()=>owner.Rescue());Button("Save checkpoint",()=>owner.Checkpoint());break;
                case AppPhase.Paused:
                    Text("Simulation paused; run elapsed time continues. Grid is for manual envelope review only, not evidence of perceptual validation.");Button("Resume",()=>{owner.Fixture.GridView=false;app.ResumePause();});Button("Save checkpoint",()=>owner.Checkpoint());break;
                case AppPhase.Report:
                    Text("QA report: fare $"+(c.report.fare_cents/100.0).ToString("F2")+" + tip $"+(c.report.tip_cents/100.0).ToString("F2")+". No earnings are applied until all four assay responses are committed.");
                    Text("Incidents: "+c.incidents.Count+". Planned membership does not establish attention or memory.");Button("Begin Assay 1",()=>app.BeginAssay());Button("Restore checkpoint",()=>owner.Launch(true));break;
                case AppPhase.Assay:
                    if(c.probe_index==4) { Text("Four separate submissions saved. Commit the completion record, ledger and local outbox together.");Button("Complete and queue",()=>owner.Complete());break; }
                    Response(app.CurrentResponse());break;
                case AppPhase.Complete:
                    Text("Completed locally. Earnings are idempotent by run and study session. Dummy receipts are not server receipts.");
                    Text("Pending local items: "+OutboxRules.Pending(app.Snapshot().outbox));Button("Simulate acknowledgement",()=>{app.FlushOne(owner.Transport);Refresh(true);});
                    Button("Simulate timeout after accept",()=>{owner.Transport.Failure=DummyFailure.TimeoutAfterAccept;app.FlushOne(owner.Transport);owner.Transport.Failure=DummyFailure.None;Refresh(true);});
                    Button("Restore completed journal",()=>owner.Launch(true));break;
                case AppPhase.Aborted: Text("Run aborted. Start a new invocation with an explicit QA identity/session configuration.");break;
            }
            Button("Quit",()=>owner.Quit());
        }
        void Response(ResponseRecord r)
        {
            Text("Prompt "+(r.prompt_index+1)+" of 4 · "+r.prompt_version);
            var prompt=new Label(Assay.Prompts()[r.prompt_index]);prompt.AddToClassList("prompt");content.Add(prompt);
            response=new TextField { name="response-"+r.prompt_index,multiline=true,maxLength=Assay.MaximumTextLength };response.AddToClassList("response");
            response.SetValueWithoutNotify(unsaved.ContainsKey(r.response_id)?unsaved[r.response_id]:r.draft_text);content.Add(response);
            TextField field=response;string id=r.response_id;
            EventCallback<ChangeEvent<string>> changed=evt=> {
                unsaved[id]=evt.newValue;
                owner.Execute(()=>{owner.App.SaveDraft(evt.newValue);unsaved.Remove(id);diagnostic.text="Draft saved locally.";});
            };
            field.RegisterValueChangedCallback(changed);detach.Add(()=>field.UnregisterValueChangedCallback(changed));
            Button("Submit",()=> {
                bool blank=string.IsNullOrWhiteSpace(field.value);
                if(blank&&!confirmingBlank) { confirmingBlank=true;diagnostic.text="This response is blank. Choose Confirm blank response to submit deliberately.";RefreshBlank(id,field);return; }
                owner.App.RetrySubmission(id,field.value,false);unsaved.Remove(id);key="";
            });
            Button("Retry draft save",()=>{owner.App.SaveDraft(field.value);unsaved.Remove(id);diagnostic.text="Draft saved locally.";});
            Button("Restore saved state",()=>owner.Launch(true));
            field.Focus();
        }
        void RefreshBlank(string id,TextField field)
        {
            Button("Confirm blank response",()=>{
                Guard.Require(string.IsNullOrWhiteSpace(field.value),"blank-changed","text changed; use Submit for a nonblank response");
                owner.App.RetrySubmission(id,field.value,true);unsaved.Remove(id);confirmingBlank=false;key="";
            });
            Button("Keep editing",()=>{confirmingBlank=false;diagnostic.text="Blank not submitted.";key="";Refresh(true);});
        }
        void Text(string value) { content.Add(new Label(value)); }
        void Button(string text,Action action)
        {
            Action callback=()=>{owner.Execute(action);Refresh();};var button=new Button(callback) { text=text };actions.Add(button);detach.Add(()=>button.clicked-=callback);
        }
        public void Error(Exception e)
        {
            diagnostic.text=e is ContractException?e.Message:"Local operation failed ("+e.GetType().Name+"). No automatic retry or data discard. Resolve storage and restore.";
            if(owner.App==null) { content.Clear();Text("Launch stopped. No existing data were overwritten. Resolve the reported issue before restarting this candidate.");Button("Quit",()=>owner.Quit()); }
            if(owner.App!=null&&owner.App.DurabilityStopped) {
                status.text="DURABILITY STOPPED — typed text remains in this field until this process exits.";
                Button("Reload committed disk state",()=>owner.Launch(true));
            }
        }
        public void Notice(string message) { diagnostic.text=message; }
        void ClearBindings() { foreach(var d in detach)d();detach.Clear(); }
        public void Dispose() { if(disposed)return;disposed=true;ClearBindings();if(document!=null)UnityEngine.Object.Destroy(document);if(panel!=null)UnityEngine.Object.Destroy(panel); }
    }
}
