using System;
using Popmem.Domain;

namespace Popmem.Application
{
    public interface IClock { double MonotonicSeconds { get; } DateTimeOffset UtcNow { get; } }
    public interface IStateStore : IDisposable
    {
        bool Exists(string key);
        T Read<T>(string key);
        void Write<T>(string key,T value,bool immutable=false);
    }
    public interface IDataTransport
    { TransportReceipt Send(string payloadId,string hash,string canonicalPayload); }
    public interface IResponseCapture
    {
        ResponseRecord CurrentResponse();
        void SaveDraft(string text);
        bool SubmitResponse(string text,bool confirmBlank);
    }
}
