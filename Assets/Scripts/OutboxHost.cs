using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Popmem.Application;
using Popmem.Domain;
using Popmem.Runtime.Assay;
using Popmem.Runtime.Assay.Unity;
using Popmem.Runtime.Outbox.Unity;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public sealed class OutboxHostStringEvent : UnityEvent<string> { }

public sealed class OutboxHost : MonoBehaviour
{
    [Header("Assign scene components")]
    [SerializeField] private AssayComponent assay;
    [SerializeField] private LocalOutboxComponent outbox;

    // Forward this to the FSM's OUTBOX_FAILED event if payload preparation fails.
    public OutboxHostStringEvent preparationFailed = new OutboxHostStringEvent();

    private FileStateStore store;
    private string initializationError;

    private void Awake()
    {
        try
        {
            string root = Path.Combine(
                Application.persistentDataPath,
                "PopmemOutboxLocal"
            );

            store = new FileStateStore(root);

            // This transport deliberately cannot send anything.
            // Enqueue does not call it; FlushOne would, and would fail.
            outbox.Initialize(
                store,
                new HostClock(),
                new NoNetworkTransport(),
                "golden_world_outbox"
            );
        }
        catch (Exception error)
        {
            initializationError = error.Message;
            UnityEngine.Debug.LogError(
                "Outbox initialization failed: " + error,
                this
            );
        }
    }

    // Call this once from the PlayMaker queue_result state.
    public void QueueCompletedRun()
    {
        try
        {
            if (!string.IsNullOrEmpty(initializationError))
                throw new InvalidOperationException(initializationError);

            if (assay == null)
                throw new InvalidOperationException("AssayComponent is not assigned.");

            if (outbox == null || outbox.Queue == null)
                throw new InvalidOperationException("Outbox is not initialized.");

            AssayState snapshot = assay.Snapshot();

            if (snapshot == null || string.IsNullOrWhiteSpace(snapshot.run_id))
                throw new InvalidOperationException("Assay snapshot or run ID is missing.");

            if (snapshot.responses == null)
                throw new InvalidOperationException("Assay snapshot has no response list.");

            var submitted = snapshot.responses
                .Where(response => response != null && response.submitted)
                .Select(response => new QueuedAnswer
                {
                    response_id = response.response_id,
                    prompt_index = response.prompt_index,
                    final_text = response.final_text,
                    blank_confirmed = response.blank_confirmed,
                    submitted_utc = response.submitted_utc
                })
                .OrderBy(response => response.prompt_index)
                .ToList();

            if (snapshot.prompt_index != 4 ||
    		submitted.Count != 4 ||
    		!submitted.Select(answer => answer.prompt_index)
              		.SequenceEqual(new[] { 0, 1, 2, 3 }))
		{
    		throw new InvalidOperationException(
        		"The assay must have four submitted responses before queueing."
    		);
		}

            var payload = new AssayResultPayload
            {
                schema_version = 1,
                dummy_qa = true,
                run_id = snapshot.run_id,
                responses = submitted
            };

            // Use the stable assay run ID as the payload ID. Retrying the same
            // run with identical content is idempotent in the outbox.
            outbox.payloadId = snapshot.run_id;
            outbox.payloadJson = JsonUtility.ToJson(payload);
            outbox.Enqueue();
        }
        catch (Exception error)
        {
            UnityEngine.Debug.LogError("Could not prepare outbox payload: " + error, this);
            preparationFailed.Invoke(error.GetType().Name);
        }
    }

    private void OnDestroy()
    {
        if (store != null)
        {
            store.Dispose();
            store = null;
        }
    }

    [Serializable]
    private sealed class AssayResultPayload
    {
        public int schema_version;
        public bool dummy_qa;
        public string run_id;
        public List<QueuedAnswer> responses;
    }

    [Serializable]
    private sealed class QueuedAnswer
    {
        public string response_id;
        public int prompt_index;
        public string final_text;
        public bool blank_confirmed;
        public string submitted_utc;
    }

    private sealed class HostClock : IClock
    {
        private readonly long startTimestamp = Stopwatch.GetTimestamp();

        public double MonotonicSeconds
        {
            get
            {
                return (Stopwatch.GetTimestamp() - startTimestamp)
                    / (double)Stopwatch.Frequency;
            }
        }

        public DateTimeOffset UtcNow
        {
            get { return DateTimeOffset.UtcNow; }
        }
    }

    private sealed class NoNetworkTransport : IDataTransport
    {
        public TransportReceipt Send(string payloadId, string hash, string canonicalPayload)
        {
            throw new NotSupportedException(
                "Network sending is intentionally disabled for this local queue test."
            );
        }
    }
}
