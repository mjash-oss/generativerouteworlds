using System;
using System.Collections.Generic;
using Popmem.Domain;
using UnityEngine.UIElements;

namespace Popmem.Runtime.Assay.Unity
{
    // Embeds into supplied UI Toolkit containers. No Resources assets, scene searches or Launch root.
    public sealed class AssayPresenter : IDisposable
    {
        readonly IAssaySession session;
        readonly Action<Exception> onError;
        readonly Action onChanged;
        readonly VisualElement content=new VisualElement(),actions=new VisualElement();
        readonly Label diagnostic=new Label();
        readonly List<Action> detach=new List<Action>(),confirmationDetach=new List<Action>();
        TextField field;
        VisualElement confirmation;
        string responseId="";
        bool disposed,confirmingBlank,visible=true;
        public TextField ActiveField { get { return field; } }
        public bool ModalOwnsInput { get { return confirmingBlank; } }
        public string LastDiagnostic { get { return diagnostic.text; } }
        public event Action Completed;

        public AssayPresenter(VisualElement contentParent,VisualElement actionsParent,IAssaySession session,Action<Exception> onError=null,Action onChanged=null)
        {
            if(contentParent==null)throw new ArgumentNullException(nameof(contentParent));
            if(actionsParent==null)throw new ArgumentNullException(nameof(actionsParent));
            this.session=session??throw new ArgumentNullException(nameof(session));this.onError=onError;this.onChanged=onChanged;
            content.name="popmem-assay-content";actions.name="popmem-assay-actions";
            contentParent.Add(content);actionsParent.Add(actions);Refresh();
        }
        public void SetVisible(bool value)
        {
            visible=value;content.style.display=value?DisplayStyle.Flex:DisplayStyle.None;actions.style.display=value?DisplayStyle.Flex:DisplayStyle.None;
        }
        public void Refresh()
        {
            if(disposed)return;
            if(session.IsComplete) { Clear();content.Add(new Label("All four responses are saved locally."));return; }
            var response=session.CurrentResponse();
            if(field!=null&&responseId==response.response_id)return; // Preserve unsaved native text after a write error.
            Clear();responseId=response.response_id;
            content.Add(new Label("Prompt "+(response.prompt_index+1)+" of 4 · "+response.prompt_version));
            var prompt=new Label(Popmem.Domain.Assay.Prompts()[response.prompt_index]);prompt.AddToClassList("prompt");prompt.style.whiteSpace=WhiteSpace.Normal;content.Add(prompt);
            // Do not use maxLength: silent widget truncation would alter the response before validation.
            field=new TextField { name="response-"+response.prompt_index,multiline=true };
            field.AddToClassList("response");field.style.minHeight=150;field.SetValueWithoutNotify(response.draft_text);content.Add(field);content.Add(diagnostic);
            TextField current=field;string id=responseId;
            EventCallback<ChangeEvent<string>> changed=evt=> {
                CancelBlank();Run(()=>{session.SaveDraft(evt.newValue);diagnostic.text="Draft saved locally.";});
            };
            current.RegisterValueChangedCallback(changed);detach.Add(()=>current.UnregisterValueChangedCallback(changed));
            AddButton(actions,"Submit",()=> {
                if(string.IsNullOrWhiteSpace(current.value)) { ShowBlankConfirmation(id,current);return; }
                Submit(id,current.value,false);
            });
            AddButton(actions,"Retry draft save",()=>Run(()=>{session.SaveDraft(current.value);diagnostic.text="Draft saved locally.";}));
            confirmation=new VisualElement();actions.Add(confirmation);current.Focus();
        }
        void Submit(string id,string text,bool blank)
        {
            Run(()=> {
                bool accepted=session.RetrySubmission(id,text,blank);
                if(!accepted)return;
                bool complete=session.IsComplete;Refresh();
                onChanged?.Invoke();if(complete)Completed?.Invoke();
            });
        }
        void ShowBlankConfirmation(string id,TextField current)
        {
            if(confirmingBlank)return;confirmingBlank=true;
            diagnostic.text="This response is blank. Confirm only if you intend to leave it blank.";
            AddButton(confirmation,"Confirm blank response",()=> {
                if(!string.IsNullOrWhiteSpace(current.value)) { CancelBlank();diagnostic.text="Text changed. Use Submit.";return; }
                Submit(id,current.value,true);
            });
            AddButton(confirmation,"Keep editing",()=>{CancelBlank();diagnostic.text="Blank not submitted.";current.Focus();});
        }
        void CancelBlank() { confirmingBlank=false;foreach(var callback in confirmationDetach)callback();confirmationDetach.Clear();confirmation?.Clear(); }
        void Run(Action action)
        {
            if(disposed||!visible)return;
            try { action(); }
            catch(Exception error) {
                // Never include response text or exception messages in automatic logs.
                diagnostic.text="Save/submit failed ("+(error is ContractException?((ContractException)error).Code:error.GetType().Name)+"): response retained in this field. Resolve the error before continuing.";
                onError?.Invoke(error);
            }
        }
        void AddButton(VisualElement parent,string text,Action callback)
        { Action safe=()=>{if(!disposed&&visible)callback();};var button=new Button(safe) { text=text };parent.Add(button);(parent==confirmation?confirmationDetach:detach).Add(()=>button.clicked-=safe); }
        void Clear()
        {
            CancelBlank();foreach(var callback in detach)callback();detach.Clear();
            content.Clear();actions.Clear();field=null;responseId="";confirmation=null;confirmingBlank=false;diagnostic.text="";
        }
        public void Dispose()
        { if(disposed)return;disposed=true;Clear();content.RemoveFromHierarchy();actions.RemoveFromHierarchy();Completed=null; }
    }
}
