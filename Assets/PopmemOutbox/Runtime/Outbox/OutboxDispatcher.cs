using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Popmem.Application;
using Popmem.Domain;

namespace Popmem.Runtime.Outbox
{
    public interface IReceiptValidator
    {
        bool Simulated { get; }
        void Validate(OutboxItem item,TransportReceipt receipt);
    }
    public sealed class SimulatedReceiptValidator : IReceiptValidator
    {
        public bool Simulated { get { return true; } }
        public void Validate(OutboxItem item,TransportReceipt receipt) { OutboxRules.CheckReceipt(item,receipt); }
    }

    // Shares the same ordering for a standalone queue and an existing atomic profile journal.
    // The host owns transactions: persist a copied list before publishing it to readSnapshot.
    public sealed class OutboxDispatcher
    {
        bool dispatching;
        public bool IsDispatching { get { return dispatching; } }
        public bool FlushOne(Func<List<OutboxItem>> readSnapshot,Action<Action<List<OutboxItem>>> transact,
            Func<OutboxItem,string> loadPayload,IClock clock,IDataTransport transport,IReceiptValidator validator=null)
        {
            Guard.Require(!dispatching,"outbox-reentrancy","a send is already in progress");
            Guard.Require(readSnapshot!=null&&transact!=null&&loadPayload!=null&&clock!=null&&transport!=null,"outbox-binding","snapshot, transaction, payload, clock and transport are required");
            validator=validator??new SimulatedReceiptValidator();
            dispatching=true;
            try {
                var item=readSnapshot().FirstOrDefault(x=>x.state!=OutboxStatus.Acknowledged);
                if(item==null) return false;
                string id=item.payload_id;
                transact(items=> {
                    var selected=items.Single(x=>x.payload_id==id);
                    Guard.Require(selected.attempts.Count<OutboxRules.MaximumAttempts,"attempt-history-full","operator archival review required; no history discarded");
                    string utc=Utc(clock);
                    if(selected.state==OutboxStatus.Sending&&selected.attempts.Count>0&&selected.attempts.Last().completed_utc=="") {
                        selected.attempts.Last().completed_utc=utc;
                        selected.attempts.Last().result="interrupted-unknown-outcome";
                    }
                    selected.state=OutboxStatus.Sending;
                    selected.attempts.Add(new OutboxAttempt { ordinal=selected.attempts.Count+1,started_utc=utc,simulated=validator.Simulated });
                });
                var current=readSnapshot().Single(x=>x.payload_id==id);
                TransportReceipt receipt=null; string result; bool accepted=false;
                try {
                    string body=loadPayload(current);
                    Guard.Require(body!=null&&JsonRecords.HashText(body)==current.payload_sha256,"payload-corrupt","queued payload does not match its committed hash");
                    receipt=transport.Send(id,current.payload_sha256,body);
                    OutboxRules.CheckReceiptIdentity(current,receipt);
                    Guard.Require(receipt.simulated==validator.Simulated,"receipt-mode","receipt simulation mode does not match the bound validator");
                    // Freeze external data and give validators copies: validation must not
                    // rewrite the queue identity or the receipt that will be committed.
                    receipt=JsonRecords.Copy(receipt);
                    validator.Validate(JsonRecords.Copy(current),JsonRecords.Copy(receipt));
                    accepted=true;result=validator.Simulated?"acknowledged-simulated":"acknowledged";
                }
                catch(Exception e) when(e is ContractException||e is IOException||e is TimeoutException||e is UnauthorizedAccessException) {
                    result=e is ContractException?((ContractException)e).Code:e.GetType().Name;
                }
                transact(items=> {
                    var selected=items.Single(x=>x.payload_id==id);
                    var attempt=selected.attempts.Last(); attempt.completed_utc=Utc(clock);attempt.result=result;
                    selected.state=accepted?OutboxStatus.Acknowledged:OutboxStatus.Pending;
                    selected.receipt=accepted?receipt:null;
                });
                return accepted;
            }
            finally { dispatching=false; }
        }
        static string Utc(IClock clock)
        { return clock.UtcNow.ToUniversalTime().ToString("O",CultureInfo.InvariantCulture); }
    }
}
