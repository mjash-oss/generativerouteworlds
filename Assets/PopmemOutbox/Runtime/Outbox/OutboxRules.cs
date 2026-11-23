using System.Collections.Generic;
using System.Linq;
using Popmem.Domain;

namespace Popmem.Application
{
    // Kept in its original namespace for source and stored-record compatibility.
    public static class OutboxRules
    {
        public const int Capacity=64;
        public const int MaximumAttempts=1024;
        public const int MaximumRetainedItems=1024;
        public static int Pending(IEnumerable<OutboxItem> items)
        { Guard.Require(items!=null,"missing-outbox","outbox items required"); return items.Count(x=>x.state!=OutboxStatus.Acknowledged); }
        public static void RequireRoom(IEnumerable<OutboxItem> items)
        {
            Guard.Require(items!=null,"missing-outbox","outbox items required");
            var entries=items.ToArray();
            Guard.Require(entries.Length<MaximumRetainedItems,"outbox-limit","retained queue history needs explicit archival review; nothing discarded");
            Guard.Require(Pending(entries)<Capacity,"outbox-full","acknowledge pending items, then retry; nothing discarded");
        }
        public static void CheckReceiptIdentity(OutboxItem item,TransportReceipt receipt)
        {
            Guard.Require(item!=null,"missing-outbox-item","queued item required");
            Guard.Require(receipt!=null,"missing-ack","transport returned no receipt");
            Guard.Require(receipt.payload_id==item.payload_id && receipt.payload_sha256==item.payload_sha256,"ack-mismatch","receipt identity/hash differ from committed payload");
            Guard.Require(receipt.status=="accepted"||receipt.status=="duplicate","ack-status","receipt is not acceptance");
            Guard.Require(!string.IsNullOrWhiteSpace(receipt.receipt_id),"receipt-id","receipt identity required");
        }
        public static void CheckReceipt(OutboxItem item,TransportReceipt receipt)
        {
            Guard.Require(receipt!=null,"missing-ack","dummy transport returned no receipt");
            Guard.Require(receipt.simulated,"not-simulated","reference sink accepts simulated receipts only");
            CheckReceiptIdentity(item,receipt);
            Guard.Require(receipt.receipt_id==SeedDerivation.Hash(item.payload_id,item.payload_sha256,"dummy-receipt-v1"),"receipt-id","invalid deterministic simulated receipt");
        }
    }
}
