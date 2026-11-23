using System;
using System.Linq;
using Popmem.Application;
using Popmem.Domain;
using UnityEngine;
using UnityEngine.Events;

namespace Popmem.Runtime.Outbox.Unity
{
    [Serializable] public sealed class OutboxStringEvent : UnityEvent<string> { }

    // Bind once from a small Golden World setup script. Playmaker can then Call Method
    // Enqueue/FlushOne/Restore and subscribe to these inspector-visible UnityEvents.
    [AddComponentMenu("POPMEM/Local Outbox")]
    public sealed class LocalOutboxComponent : MonoBehaviour
    {
        public string payloadId="";
        [TextArea(3,12)] public string payloadJson="{}";
        public UnityEvent ready=new UnityEvent();
        public OutboxStringEvent queued=new OutboxStringEvent();
        public OutboxStringEvent acknowledged=new OutboxStringEvent();
        public UnityEvent idle=new UnityEvent();
        public OutboxStringEvent failed=new OutboxStringEvent();
        public string LastError { get; private set; }
        public LocalOutbox Queue { get; private set; }
        IDataTransport transport;
        bool ownsQueue;

        public void Initialize(IStateStore store,IClock clock,IDataTransport transport,string journalKey="local_outbox",IReceiptValidator validator=null)
        {
            Guard.Require(Queue==null,"outbox-binding","component is already initialized");
            Guard.Require(transport!=null,"outbox-binding","transport is required");
            Queue=new LocalOutbox(store,clock,journalKey,validator);this.transport=transport;ownsQueue=true;
            ready.Invoke();
        }
        public void Bind(LocalOutbox queue,IDataTransport transport)
        {
            Guard.Require(Queue==null&&queue!=null&&transport!=null,"outbox-binding","bind one queue and transport once");
            Queue=queue;this.transport=transport;ready.Invoke();
        }
        public void Enqueue()
        {
            string id=payloadId;
            if(Execute(()=> { RequireBinding();Queue.EnqueueJson(id,payloadJson); })) queued.Invoke(id);
        }
        public void FlushOne()
        {
            string id=null;bool accepted=false;
            if(!Execute(()=> {
                RequireBinding();var item=Queue.Snapshot().items.FirstOrDefault(x=>x.state!=OutboxStatus.Acknowledged);
                if(item==null)return;
                id=item.payload_id;accepted=Queue.FlushOne(transport);
                if(!accepted)LastError=Queue.Snapshot().items.Single(x=>x.payload_id==id).attempts.Last().result;
            })) return;
            if(id==null) idle.Invoke();
            else if(accepted) acknowledged.Invoke(id);
            else failed.Invoke(LastError);
        }
        public void Restore() { if(Execute(()=> { RequireBinding();Queue.Restore(); }))ready.Invoke(); }
        void RequireBinding() { Guard.Require(Queue!=null&&transport!=null,"outbox-unbound","initialize from the scene setup component first"); }
        bool Execute(Action command)
        {
            LastError="";bool succeeded=false;
            try { command();succeeded=true; }
            catch(Exception error) { LastError=error is ContractException?((ContractException)error).Code:error.GetType().Name; }
            // Listener failures are external to the queue operation; never report a committed
            // operation as failed or invoke failed recursively because its listener throws.
            if(!succeeded)failed.Invoke(LastError);
            return succeeded;
        }
        void OnDestroy() { if(ownsQueue&&Queue!=null)Queue.Dispose(); } // Never disposes the caller's store.
    }
}
